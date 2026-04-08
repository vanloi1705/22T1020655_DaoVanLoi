function getAppRoot() {
    const root = document.body?.dataset?.appRoot ?? "";
    if (!root || root === "/") return "";
    return root.endsWith("/") ? root.slice(0, -1) : root;
}

function appUrl(path) {
    const root = getAppRoot();
    const cleanPath = (path || "")
        .replace(/^~\//, "")
        .replace(/^\/+/, "");

    if (!cleanPath) return root || "/";
    return root ? `${root}/${cleanPath}` : `/${cleanPath}`;
}

function resolveAppUrls(scope) {
    const root = scope || document;

    root.querySelectorAll("[href^='~/']").forEach(element => {
        const href = element.getAttribute("href");
        if (href) element.setAttribute("href", appUrl(href));
    });

    root.querySelectorAll("form[action^='~/']").forEach(element => {
        const action = element.getAttribute("action");
        if (action) element.setAttribute("action", appUrl(action));
    });
}

function initBackButtons(scope) {
    const root = scope || document;
    const handled = root.querySelectorAll("a[data-back='history'],button[data-back='history']");

    handled.forEach(element => {
        if (element.dataset.backBound === "1") return;

        element.dataset.backBound = "1";

        element.addEventListener("click", function (e) {
            e.preventDefault();
            e.stopPropagation();

            if (window.history.length > 1) {
                window.history.back();
            } else {
                const fallbackUrl = element.getAttribute("href") || element.dataset.backFallback || appUrl("/Home/Index");
                window.location.href = fallbackUrl.startsWith("~/") ? appUrl(fallbackUrl) : fallbackUrl;
            }
        }, true);
    });
}

function previewImage(input) {
    if (!input.files || !input.files[0]) return;

    const previewId = input.dataset.imgPreview;
    if (!previewId) return;

    const img = document.getElementById(previewId);
    if (!img) return;

    const reader = new FileReader();
    reader.onload = function (e) {
        img.src = e.target.result;
    };
    reader.readAsDataURL(input.files[0]);
}

function initMoneyInput(scope) {
    const root = scope || document;
    root.querySelectorAll(".money-input").forEach(element => {
        if (element.dataset.numericInitialized === "1") return;
        new AutoNumeric(element, {
            digitGroupSeparator: '.',
            decimalCharacter: ',',
            decimalPlaces: 0,
            unformatOnSubmit: true
        });
        element.dataset.numericInitialized = "1";
    });
}

function closeCommonModal() {
    const modalElement = document.getElementById('dialogModal');
    if (!modalElement) return;
    const modalInstance = bootstrap.Modal.getInstance(modalElement)
        || new bootstrap.Modal(modalElement);
    modalInstance.hide();
}

function paginationSearch(event, form, page) {
    if (event) event.preventDefault();
    if (!form) return;

    const url = form.action;
    const method = (form.method || "GET").toUpperCase();
    const targetId = form.dataset.target;

    const formData = new FormData(form);
    formData.set("page", page);

    let fetchUrl = url;
    if (method === "GET") {
        const params = new URLSearchParams(formData).toString();
        fetchUrl = url + "?" + params;
    }

    let targetEl = null;
    if (targetId) {
        targetEl = document.getElementById(targetId);
        if (targetEl) {
            targetEl.innerHTML = `
                <div class="text-center py-4">
                    <span>Đang tải dữ liệu...</span>
                </div>`;
        }
    }

    fetch(fetchUrl, {
        method: method,
        body: method === "GET" ? null : formData
    })
        .then(res => res.text())
        .then(html => {
            if (targetEl) {
                targetEl.innerHTML = html;
                resolveAppUrls(targetEl);
                initMoneyInput(targetEl);
                initBackButtons(targetEl);
            }
        })
        .catch(() => {
            if (targetEl) {
                targetEl.innerHTML = `
                <div class="text-danger">
                    Không tải được dữ liệu
                </div>`;
            }
        });
}

(function () {
    const modalEl = document.getElementById("dialogModal");
    if (!modalEl) return;

    const modalContent = modalEl.querySelector(".modal-content");

    modalEl.addEventListener('hidden.bs.modal', function () {
        modalContent.innerHTML = '';
    });

    window.openModal = function (event, link) {
        if (!link) return;
        if (event) event.preventDefault();

        const rawUrl = link.getAttribute("href");
        const url = rawUrl && rawUrl.startsWith("~/") ? appUrl(rawUrl) : rawUrl;

        modalContent.innerHTML = `
            <div class="modal-body text-center py-5">
                <span>Đang tải dữ liệu...</span>
            </div>`;

        let modal = bootstrap.Modal.getInstance(modalEl);
        if (!modal) {
            modal = new bootstrap.Modal(modalEl, {
                backdrop: 'static',
                keyboard: false
            });
        }

        modal.show();

        fetch(url)
            .then(res => res.text())
            .then(html => {
                modalContent.innerHTML = html;
                resolveAppUrls(modalContent);
                initMoneyInput(modalContent);
                initBackButtons(modalContent);
            })
            .catch(() => {
                modalContent.innerHTML = `
                    <div class="modal-body text-danger">
                        Không tải được dữ liệu
                    </div>`;
            });
    };
})();

function showCart() {
    const cartElement = document.getElementById('cart');
    if (!cartElement) return;

    fetch(appUrl('/Order/ShowCart'), {
        method: 'GET'
    })
        .then(response => {
            if (!response.ok) {
                throw new Error('Lỗi khi tải giỏ hàng');
            }
            return response.text();
        })
        .then(html => {
            cartElement.innerHTML = html;
            resolveAppUrls(cartElement);
            initMoneyInput(cartElement);
            initBackButtons(cartElement);
        })
        .catch(error => {
            console.error('Error:', error);
            cartElement.innerHTML = '<p>Lỗi tải giỏ hàng</p>';
        });
}

document.addEventListener('DOMContentLoaded', function () {
    resolveAppUrls(document);
    initMoneyInput(document);
    initBackButtons(document);
});

function parseMoneyValue(value) {
    if (value === null || value === undefined) return 0;
    value = value.toString().replace(/\./g, '').replace(/,/g, '').trim();
    const n = parseFloat(value);
    return isNaN(n) ? 0 : n;
}

async function readJsonResponse(response) {
    const contentType = response.headers.get('content-type') || '';
    if (!response.ok) {
        const text = await response.text();
        throw new Error(text || 'Máy chủ phản hồi lỗi.');
    }

    if (contentType.includes('application/json')) {
        return await response.json();
    }

    const text = await response.text();
    throw new Error(text || 'Phản hồi không hợp lệ.');
}

function getApiResultCode(result) {
    if (result.code !== undefined) return parseInt(result.code);
    if (result.Code !== undefined) return parseInt(result.Code);
    if (result.status !== undefined) return parseInt(result.status);
    if (result.Status !== undefined) return parseInt(result.Status);
    if (result.data !== undefined && !isNaN(parseInt(result.data))) return parseInt(result.data);
    if (result.Data !== undefined && !isNaN(parseInt(result.Data))) return parseInt(result.Data);
    return 0;
}

function getApiResultMessage(result, fallback) {
    return result.message || result.Message || fallback || 'Có lỗi xảy ra.';
}

async function orderUpdateCartItem(form) {
    try {
        if (!form) return;

        const formData = new FormData(form);
        const rawSalePrice = formData.get('SalePrice') ?? formData.get('salePrice') ?? 0;
        formData.set('salePrice', parseMoneyValue(rawSalePrice));

        const orderId = parseInt(formData.get('OrderID') || formData.get('orderID') || '0');

        const response = await fetch(appUrl('/Order/UpdateCartItem'), {
            method: 'POST',
            body: formData
        });

        const result = await readJsonResponse(response);
        if (getApiResultCode(result) <= 0) {
            alert(getApiResultMessage(result, 'Không thể cập nhật mặt hàng.'));
            return;
        }

        closeCommonModal();

        if (orderId > 0) {
            window.location.href = appUrl('/Order/Detail/' + orderId);
        } else {
            showCart();
        }
    } catch (err) {
        alert('Lỗi cập nhật mặt hàng: ' + err.message);
    }
}

async function orderDeleteCartItem(orderId, productId) {
    try {
        const formData = new FormData();
        formData.append('id', orderId || 0);
        formData.append('productId', productId || 0);

        const response = await fetch(appUrl('/Order/DeleteCartItem'), {
            method: 'POST',
            body: formData
        });

        const result = await readJsonResponse(response);
        if (getApiResultCode(result) <= 0) {
            alert(getApiResultMessage(result, 'Không thể xóa mặt hàng.'));
            return;
        }

        closeCommonModal();

        if (orderId && parseInt(orderId) > 0) {
            window.location.href = appUrl('/Order/Detail/' + orderId);
        } else {
            showCart();
        }
    } catch (err) {
        alert('Lỗi xóa mặt hàng: ' + err.message);
    }
}