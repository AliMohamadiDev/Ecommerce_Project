const cookieName = "cart-items";
const maxQuantityPerProduct = 99;

function readCart() {
    const raw = $.cookie(cookieName);
    if (!raw) return [];

    try {
        const parsed = JSON.parse(raw);
        if (!Array.isArray(parsed)) return [];

        return parsed
            .map(item => ({
                id: Number(item.id ?? item.Id),
                count: Number(item.count ?? item.Count)
            }))
            .filter(item =>
                Number.isSafeInteger(item.id) &&
                item.id > 0 &&
                Number.isSafeInteger(item.count) &&
                item.count > 0 &&
                item.count <= maxQuantityPerProduct);
    } catch {
        $.removeCookie(cookieName, { path: "/" });
        return [];
    }
}

function saveCart(products) {
    if (!products.length) {
        $.removeCookie(cookieName, { path: "/" });
        return;
    }

    $.cookie(cookieName, JSON.stringify(products), {
        expires: 2,
        path: "/",
        secure: window.location.protocol === "https:",
        sameSite: "Lax"
    });
}

function addToCart(id, name, price, picture) {
    const productId = Number(id);
    const requestedCount = Number($("#productCount").val() || 1);

    if (!Number.isSafeInteger(productId) || productId <= 0 ||
        !Number.isSafeInteger(requestedCount) ||
        requestedCount <= 0 || requestedCount > maxQuantityPerProduct) {
        return;
    }

    const products = readCart();
    const existing = products.find(x => x.id === productId);

    if (existing) {
        const nextCount = existing.count + requestedCount;
        if (nextCount > maxQuantityPerProduct) {
            alert("حداکثر تعداد مجاز برای هر کالا " + maxQuantityPerProduct + " عدد است.");
            return;
        }
        existing.count = nextCount;
    } else {
        products.push({ id: productId, count: requestedCount });
    }

    saveCart(products);
    updateCart();
}

function updateCart() {
    const products = readCart();
    const totalCount = products.reduce((sum, item) => sum + item.count, 0);
    $("#cart_items_count").text(totalCount);

    const wrapper = $("#cart_items_wrapper");
    wrapper.empty();

    products.forEach(item => {
        // Build DOM nodes and use textContent via jQuery .text(); never inject cookie data as HTML.
        const row = $("<div>").addClass("single-cart-item");
        const content = $("<div>").addClass("content");
        const title = $("<p>").addClass("product-title")
            .text("محصول #" + item.id);
        const count = $("<p>").addClass("count")
            .text("تعداد: " + item.count);
        const remove = $("<button>")
            .attr("type", "button")
            .addClass("remove-icon")
            .attr("aria-label", "حذف محصول " + item.id)
            .text("×")
            .on("click", () => removeFromCart(item.id));

        content.append(title, count);
        row.append(remove, content);
        wrapper.append(row);
    });
}

function removeFromCart(id) {
    const productId = Number(id);
    const products = readCart().filter(x => x.id !== productId);
    saveCart(products);
    updateCart();
}

function changeCartItemCount(id, totalId, count) {
    const productId = Number(id);
    const quantity = Number(count);

    if (!Number.isSafeInteger(productId) || productId <= 0 ||
        !Number.isSafeInteger(quantity) ||
        quantity <= 0 || quantity > maxQuantityPerProduct) {
        window.location.reload();
        return;
    }

    const products = readCart();
    const product = products.find(x => x.id === productId);
    if (!product) {
        window.location.reload();
        return;
    }

    product.count = quantity;
    saveCart(products);

    // Unit price is server-owned; reload so the server recalculates authoritative totals and stock.
    window.location.reload();
}
