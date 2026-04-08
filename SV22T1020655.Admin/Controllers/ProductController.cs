using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Catalog;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearch";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);

            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    MaxPrice = 0,
                    MinPrice = 0,
                    CategoryID = 0,
                    SupplierID = 0
                };

            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.MinPrice < 0) input.MinPrice = 0;
            if (input.MaxPrice < 0) input.MaxPrice = 0;

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Mặt hàng";
            return View("Edit", new Product()
            {
                ProductID = 0,
                IsSelling = true,
                Photo = "nophoto.png"
            });
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto, bool removePhoto = false)
        {
            ViewBag.Title = data.ProductID == 0 ? "Bổ sung Mặt hàng" : "Cập nhật thông tin Mặt hàng";

            data.ProductName = data.ProductName?.Trim() ?? "";
            data.ProductDescription = data.ProductDescription?.Trim() ?? "";
            data.Unit = data.Unit?.Trim() ?? "";
            data.Photo = data.Photo?.Trim() ?? "nophoto.png";

            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");
            if (!data.CategoryID.HasValue || data.CategoryID.Value <= 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");
            if (!data.SupplierID.HasValue || data.SupplierID.Value <= 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");
            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");
            if (data.Price <= 0)
                ModelState.AddModelError(nameof(data.Price), "Giá bán phải lớn hơn 0");

            var allProducts = await CatalogDataService.ListProductsAsync(new ProductSearchInput
            {
                Page = 1,
                PageSize = 10000,
                SearchValue = "",
                CategoryID = 0,
                SupplierID = 0,
                MinPrice = 0,
                MaxPrice = 0
            });

            bool duplicatedProduct = allProducts.DataItems.Any(x =>
                x.ProductID != data.ProductID &&
                x.SupplierID == data.SupplierID &&
                string.Equals((x.ProductName ?? "").Trim(), data.ProductName, StringComparison.OrdinalIgnoreCase));

            if (duplicatedProduct)
                ModelState.AddModelError(nameof(data.ProductName), "Nhà cung cấp này đã có mặt hàng trùng tên.");

            if (!ModelState.IsValid)
                return View("Edit", data);

            var folder = Path.Combine(ApplicationContext.WWWRootPath, "images", "products");
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            if (removePhoto)
            {
                if (!string.IsNullOrWhiteSpace(data.Photo) && !string.Equals(data.Photo, "nophoto.png", StringComparison.OrdinalIgnoreCase))
                {
                    string oldFile = Path.Combine(folder, data.Photo);
                    if (System.IO.File.Exists(oldFile))
                        System.IO.File.Delete(oldFile);
                }
                data.Photo = "nophoto.png";
            }

            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                if (!string.IsNullOrWhiteSpace(data.Photo) && !string.Equals(data.Photo, "nophoto.png", StringComparison.OrdinalIgnoreCase))
                {
                    string oldFile = Path.Combine(folder, data.Photo);
                    if (System.IO.File.Exists(oldFile))
                        System.IO.File.Delete(oldFile);
                }

                var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(uploadPhoto.FileName)}";
                var filePath = Path.Combine(folder, fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await uploadPhoto.CopyToAsync(stream);
                data.Photo = fileName;
            }

            data.Photo = string.IsNullOrWhiteSpace(data.Photo) ? "nophoto.png" : data.Photo;

            if (data.ProductID == 0)
                await CatalogDataService.AddProductAsync(data);
            else
                await CatalogDataService.UpdateProductAsync(data);

            TempData["SuccessMessage"] = data.ProductID == 0 ? "Đã bổ sung mặt hàng." : "Đã cập nhật mặt hàng.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            ViewBag.CanDelete = true;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Product model)
        {
            bool deleted = await CatalogDataService.DeleteProductAsync(model.ProductID);
            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
                ? "Đã xóa mặt hàng."
                : "Không thể xóa mặt hàng.";

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Detail(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            return View(model);
        }

        public async Task<IActionResult> ListAttributes(int id)
        {
            ViewBag.ProductID = id;
            var model = await CatalogDataService.ListAttributesAsync(id);
            return PartialView(model);
        }

        public async Task<IActionResult> CreateAttribute(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            ViewBag.Title = "Bổ sung thuộc tính cho Mặt hàng";
            return View("EditAttribute", new ProductAttribute()
            {
                AttributeID = 0,
                ProductID = id,
                DisplayOrder = 1
            });
        }

        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            var data = await CatalogDataService.GetAttributeAsync(attributeId);
            if (data == null || data.ProductID != id)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.Title = "Cập nhật thuộc tính của Mặt hàng";
            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (data.ProductID <= 0)
                ModelState.AddModelError(nameof(data.ProductID), "Mã mặt hàng không hợp lệ.");
            else
            {
                var product = await CatalogDataService.GetProductAsync(data.ProductID);
                if (product == null)
                    ModelState.AddModelError(nameof(data.ProductID), "Mặt hàng không tồn tại hoặc đã bị xóa.");
            }

            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị thuộc tính");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính cho Mặt hàng" : "Cập nhật thuộc tính của Mặt hàng";
                return View("EditAttribute", data);
            }

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            TempData["SuccessMessage"] = "Đã lưu thuộc tính.";
            return RedirectToAction(nameof(Edit), new { id = data.ProductID });
        }

        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model != null && model.ProductID == id)
                await CatalogDataService.DeleteAttributeAsync(attributeId);

            TempData["SuccessMessage"] = "Đã xóa thuộc tính.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        public async Task<IActionResult> ListPhotos(int id)
        {
            ViewBag.ProductID = id;
            var model = await CatalogDataService.ListPhotosAsync(id);
            return PartialView(model);
        }

        public async Task<IActionResult> CreatePhoto(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction(nameof(Index));

            ViewBag.Title = "Bổ sung ảnh cho mặt hàng";
            return View("EditPhoto", new ProductPhoto()
            {
                PhotoID = 0,
                ProductID = id,
                IsHidden = false,
                DisplayOrder = 1,
                Description = ""
            });
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            var data = await CatalogDataService.GetPhotoAsync(photoId);
            if (data == null || data.ProductID != id)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.Title = "Cập nhật ảnh mặt hàng";
            return View("EditPhoto", data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto, bool removePhoto = false)
        {
            if (data.ProductID <= 0)
                ModelState.AddModelError(nameof(data.ProductID), "Mã mặt hàng không hợp lệ.");

            data.Description = data.Description?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(data.Description))
                data.Description = "Ảnh sản phẩm";

            var folder = Path.Combine(ApplicationContext.WWWRootPath, "images", "products");
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            if (removePhoto)
            {
                if (!string.IsNullOrWhiteSpace(data.Photo) && !string.Equals(data.Photo, "nophoto.png", StringComparison.OrdinalIgnoreCase))
                {
                    string oldFile = Path.Combine(folder, data.Photo);
                    if (System.IO.File.Exists(oldFile))
                        System.IO.File.Delete(oldFile);
                }
                data.Photo = "";
            }

            if (uploadPhoto != null && uploadPhoto.Length > 0)
            {
                if (!string.IsNullOrWhiteSpace(data.Photo) && !string.Equals(data.Photo, "nophoto.png", StringComparison.OrdinalIgnoreCase))
                {
                    string oldFile = Path.Combine(folder, data.Photo);
                    if (System.IO.File.Exists(oldFile))
                        System.IO.File.Delete(oldFile);
                }

                var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(uploadPhoto.FileName)}";
                var filePath = Path.Combine(folder, fileName);
                using var stream = new FileStream(filePath, FileMode.Create);
                await uploadPhoto.CopyToAsync(stream);
                data.Photo = fileName;
            }

            if (string.IsNullOrWhiteSpace(data.Photo))
                ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn ảnh");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.PhotoID == 0 ? "Bổ sung ảnh cho mặt hàng" : "Cập nhật ảnh mặt hàng";
                return View("EditPhoto", data);
            }

            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            TempData["SuccessMessage"] = "Đã lưu ảnh mặt hàng.";
            return RedirectToAction(nameof(Edit), new { id = data.ProductID });
        }

        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null || model.ProductID != id)
                return RedirectToAction(nameof(Edit), new { id });

            ViewBag.Title = "Xóa ảnh mặt hàng";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePhoto(ProductPhoto model)
        {
            if (model.PhotoID > 0)
                await CatalogDataService.DeletePhotoAsync(model.PhotoID);

            TempData["SuccessMessage"] = "Đã xóa ảnh mặt hàng.";
            return RedirectToAction(nameof(Edit), new { id = model.ProductID });
        }
    }
}