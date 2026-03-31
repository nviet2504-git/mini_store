document.addEventListener("DOMContentLoaded", () => {
    initApp();
});

async function initApp() {
    applyHomeLinks();
    updateNavUI();

    const path = window.location.pathname;
    if (path.includes("cart.html")) {
        renderCart();
    } else if (!path.includes("product-detail.html")) {
        await loadProducts();
        setupSearch();
        setupFilters();
        loadBestSellers();
        loadHomeReviews();
    }
}

function applyHomeLinks() {
    document.querySelectorAll("[data-home-link='true']").forEach((el) => {
        el.setAttribute("href", getHomeUrl());
    });
}

async function loadProducts(params = {}) {
    const productGrid = document.querySelector(".product-grid");
    if (!productGrid) return;
    productGrid.innerHTML = "<p style=\"text-align:center;grid-column:1/-1;\">Loading products...</p>";

    try {
        const query = buildQueryString(params);
        const products = await apiJson(`/products${query}`);
        renderProducts(products);
    } catch {
        productGrid.innerHTML = "<p style=\"text-align:center;grid-column:1/-1;color:var(--danger);\">Could not load products. Please check backend.</p>";
    }
}

function renderProducts(products, keyword = "") {
    const grid = document.querySelector(".product-grid");
    if (!grid) return;

    if (!products.length) {
        grid.innerHTML = "<div style=\"text-align:center;grid-column:1/-1;\"><p>No products found.</p></div>";
        return;
    }

    grid.innerHTML = products.map((p) => {
        const imgs = parseImageUrls(p.imageUrls);
        const imgSrc = imgs.length ? imgs[0] : `https://via.placeholder.com/300x200?text=${encodeURIComponent(p.name)}`;
        let displayName = p.name;

        if (keyword) {
            const rx = new RegExp(`(${keyword.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")})`, "gi");
            displayName = displayName.replace(rx, "<mark>$1</mark>");
        }

        const priceHtml = p.discountedPrice
            ? `<span class="price-original">$${p.price.toLocaleString()}</span><span class="price-discounted">$${p.discountedPrice.toLocaleString()}</span>`
            : `<span style="font-weight:800;color:var(--blue-600);">$${p.price.toLocaleString()}</span>`;

        return `
        <div class="card">
            <img src="${imgSrc}" alt="${p.name}" style="width:100%;height:210px;object-fit:cover;" onerror="this.src='https://via.placeholder.com/300x200?text=${encodeURIComponent(p.name)}'">
            <div class="card-body">
                <small style="color:var(--muted);text-transform:uppercase;font-size:0.75rem;">${p.brand}</small>
                <h3 class="card-title" style="margin:0.45rem 0;">${displayName}</h3>
                <p class="card-price" style="margin-bottom:1rem;">${priceHtml}</p>
                <div class="card-footer">
                    <button class="btn btn-primary" style="flex:1;" onclick='addToCart(${JSON.stringify({ id: p.id, name: p.name, price: p.discountedPrice || p.price, imageUrls: p.imageUrls })})'>
                        Add to Cart
                    </button>
                    <a href="${getPageUrl(`product-detail.html?id=${p.id}`)}" class="btn btn-secondary" style="flex:0.8;">Details</a>
                </div>
            </div>
        </div>`;
    }).join("");
}

function setupSearch() {
    const bar = document.querySelector(".search-bar") || document.getElementById("search-wrapper");
    const input = bar ? bar.querySelector("input") || document.getElementById("search-input") : document.getElementById("search-input");
    if (!input) return;

    const wrapper = input.closest(".search-bar") || input.parentElement;
    wrapper.style.position = "relative";

    let suggestionsEl = document.getElementById("search-suggestions");
    if (!suggestionsEl) {
        suggestionsEl = document.createElement("div");
        suggestionsEl.id = "search-suggestions";
        suggestionsEl.className = "search-suggestions";
        suggestionsEl.style.display = "none";
        wrapper.appendChild(suggestionsEl);
    }

    let debounceTimer;
    input.addEventListener("input", (e) => {
        clearTimeout(debounceTimer);
        const q = e.target.value.trim();
        if (!q) {
            suggestionsEl.style.display = "none";
            loadProducts();
            return;
        }

        debounceTimer = setTimeout(async () => {
            try {
                const items = await apiJson(`/products/search?q=${encodeURIComponent(q)}`);
                if (!items.length) {
                    suggestionsEl.style.display = "none";
                } else {
                    suggestionsEl.style.display = "block";
                    suggestionsEl.innerHTML = items.map((s) =>
                        `<div class="suggestion-item" onclick="selectSuggestion(${s.id})">
                            <span>${highlightHtml(s.name, q)}</span>
                            <small style="color:var(--muted);">${s.brand}</small>
                        </div>`
                    ).join("");
                }

                loadProducts({ name: q });
            } catch {
                suggestionsEl.style.display = "none";
            }
        }, 260);
    });

    document.addEventListener("click", (e) => {
        if (!wrapper.contains(e.target)) suggestionsEl.style.display = "none";
    });
}

function selectSuggestion(id) {
    const suggestions = document.getElementById("search-suggestions");
    if (suggestions) suggestions.style.display = "none";
    window.location.href = getPageUrl(`product-detail.html?id=${id}`);
}

function highlightHtml(text, keyword) {
    const rx = new RegExp(`(${keyword.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")})`, "gi");
    return text.replace(rx, "<mark>$1</mark>");
}

function setupFilters() {
    const form = document.getElementById("filter-form");
    if (!form) return;

    form.addEventListener("change", () => {
        loadProducts({
            brand: document.getElementById("filter-brand")?.value || undefined,
            priceMin: document.getElementById("filter-price-min")?.value || undefined,
            priceMax: document.getElementById("filter-price-max")?.value || undefined,
            storage: document.getElementById("filter-storage")?.value || undefined,
            sort: document.getElementById("filter-sort")?.value || undefined
        });
    });

    const resetBtn = document.getElementById("filter-reset");
    if (resetBtn) {
        resetBtn.addEventListener("click", () => {
            form.reset();
            loadProducts();
        });
    }
}

function addToCart(product) {
    const cart = getCartItems();
    const existing = cart.find((i) => i.id === product.id);
    if (existing) existing.quantity = (existing.quantity || 1) + 1;
    else cart.push({ ...product, quantity: 1 });
    saveCartItems(cart);
    updateCartBadge();
    showToast(`${product.name} added to cart.`);
}

function renderCart() {
    const container = document.getElementById("cart-items");
    const emptyMsg = document.getElementById("empty-cart-msg");
    if (!container) return;

    const cart = getCartItems();
    if (!cart.length) {
        if (emptyMsg) emptyMsg.style.display = "block";
        container.innerHTML = "";
        updateCartBadge();
        return;
    }

    if (emptyMsg) emptyMsg.style.display = "none";

    let total = 0;
    container.innerHTML = cart.map((item, i) => {
        const imgs = parseImageUrls(item.imageUrls);
        const imgSrc = imgs.length ? imgs[0] : `https://via.placeholder.com/80x80?text=${encodeURIComponent(item.name)}`;
        const subtotal = item.price * (item.quantity || 1);
        total += subtotal;
        return `
        <div style="display:flex;align-items:center;gap:1rem;padding:1rem 0;border-bottom:1px solid var(--border);">
            <img src="${imgSrc}" alt="${item.name}" style="width:80px;height:80px;object-fit:cover;border-radius:10px;" onerror="this.src='https://via.placeholder.com/80x80'">
            <div style="flex:1;">
                <h4>${item.name}</h4>
                <p style="color:var(--blue-600);font-weight:700;">$${item.price.toLocaleString()}</p>
            </div>
            <div style="display:flex;align-items:center;gap:0.5rem;">
                <button class="btn btn-secondary" style="width:32px;height:32px;padding:0;" onclick="changeQty(${i},-1)">-</button>
                <span style="min-width:24px;text-align:center;">${item.quantity || 1}</span>
                <button class="btn btn-secondary" style="width:32px;height:32px;padding:0;" onclick="changeQty(${i},1)">+</button>
            </div>
            <p style="min-width:80px;text-align:right;font-weight:800;">$${subtotal.toLocaleString()}</p>
            <button class="btn btn-secondary" style="width:auto;" onclick="removeFromCart(${i})">x</button>
        </div>`;
    }).join("");

    const summary = document.getElementById("cart-summary");
    if (summary) {
        summary.innerHTML = `
        <div style="text-align:right;margin-top:1.25rem;">
            <p style="font-size:1.2rem;font-weight:800;">Total: $${total.toLocaleString()}</p>
            <a href="checkout.html" class="btn btn-primary" style="width:auto;margin-top:0.8rem;display:inline-block;">Proceed to Checkout</a>
        </div>`;
    }

    updateCartBadge();
}

function changeQty(index, delta) {
    const cart = getCartItems();
    cart[index].quantity = Math.max(1, (cart[index].quantity || 1) + delta);
    saveCartItems(cart);
    renderCart();
}

function removeFromCart(index) {
    const cart = getCartItems();
    cart.splice(index, 1);
    saveCartItems(cart);
    renderCart();
}

function updateNavUI() {
    updateCartBadge();
    const token = localStorage.getItem("token");
    const role = localStorage.getItem("role");
    const userLink = document.querySelector("a[href*='login.html']");

    if (token && userLink) {
        userLink.innerHTML = "<i class=\"fas fa-user-circle\"></i> Profile";
        userLink.href = window.location.pathname.includes("/pages/") ? "profile.html" : "pages/profile.html";

        const nav = document.querySelector(".nav-icons");
        if (nav && !document.getElementById("logout-btn")) {
            const logoutBtn = document.createElement("a");
            logoutBtn.id = "logout-btn";
            logoutBtn.href = "#";
            logoutBtn.innerHTML = "<i class=\"fas fa-sign-out-alt\"></i>";
            logoutBtn.onclick = (e) => { e.preventDefault(); logout(); };
            nav.appendChild(logoutBtn);
        }
    }

    if (role === "Admin") {
        const nav = document.querySelector(".nav-icons") || document.querySelector("nav");
        if (nav && !document.getElementById("admin-nav-link")) {
            const a = document.createElement("a");
            a.id = "admin-nav-link";
            a.href = getAdminPageUrl("dashboard.html");
            a.textContent = "Admin";
            a.style.cssText = "font-weight:700;color:var(--blue-600);";
            nav.prepend(a);
        }
    }
}

function updateCartBadge() {
    const cart = getCartItems();
    const total = cart.reduce((s, i) => s + (i.quantity || 1), 0);
    const badge = document.getElementById("cart-badge");
    if (badge) badge.textContent = total;
}

function logout() {
    ["token", "role", "username", "user"].forEach((k) => localStorage.removeItem(k));
    goHome();
}

function showToast(msg) {
    const toast = document.createElement("div");
    toast.className = "toast";
    toast.textContent = msg;
    document.body.appendChild(toast);
    setTimeout(() => toast.remove(), 2600);
}

async function loadBestSellers() {
    const grid = document.getElementById("best-sellers-grid");
    if (!grid) return;
    try {
        const products = await apiJson("/products?sort=price_desc");
        const top = products.slice(0, 4);
        if (!top.length) { grid.innerHTML = ""; return; }
        grid.innerHTML = top.map((p) => {
            const imgs = parseImageUrls(p.imageUrls);
            const imgSrc = imgs.length ? imgs[0] : `https://via.placeholder.com/300x220?text=${encodeURIComponent(p.name)}`;
            const priceHtml = p.discountedPrice
                ? `<span class="bs-price-original">$${p.price.toLocaleString()}</span><span class="bs-price">$${p.discountedPrice.toLocaleString()}</span>`
                : `<span class="bs-price">$${p.price.toLocaleString()}</span>`;
            return `
            <div class="bs-card">
                <span class="bs-badge">Best Seller</span>
                <img src="${imgSrc}" alt="${p.name}" onerror="this.src='https://via.placeholder.com/300x220?text=${encodeURIComponent(p.name)}'">
                <div class="bs-body">
                    <small class="bs-brand">${p.brand}</small>
                    <h3>${p.name}</h3>
                    <div class="bs-rating">
                        <span class="bs-stars">★★★★★</span>
                        <span class="bs-rating-num">4.8 (120+ reviews)</span>
                    </div>
                    <div class="bs-price-row">${priceHtml}</div>
                    <a href="${getPageUrl(`product-detail.html?id=${p.id}`)}" class="btn-fx btn-fx-primary">
                        View Details <i class="fas fa-arrow-right"></i>
                    </a>
                </div>
            </div>`;
        }).join("");
    } catch {
        grid.innerHTML = "<p style=\"text-align:center;grid-column:1/-1;color:#475569;\">Could not load best sellers.</p>";
    }
}

async function loadHomeReviews() {
    const grid = document.getElementById("home-reviews-grid");
    if (!grid) return;
    try {
        const products = await apiJson("/products?sort=price_desc");
        const top = products.slice(0, 6);
        const reviewArrays = await Promise.all(
            top.map((p) => apiJson(`/reviews/product/${p.id}`).catch(() => []).then((rs) => rs.map((r) => ({ ...r, productName: p.name }))))
        );
        const all = reviewArrays.flat().filter((r) => r.content && r.content.trim().length > 15);
        if (!all.length) {
            grid.innerHTML = "<p style=\"text-align:center;grid-column:1/-1;color:#475569;\">No reviews yet. Be the first to review!</p>";
            return;
        }
        const shown = all.slice(0, 6);
        grid.innerHTML = shown.map((r) => {
            const initials = (r.userName || r.username || "VB").slice(0, 2).toUpperCase();
            const stars = "★".repeat(Math.max(0, Math.min(5, r.rating || 5))) + "☆".repeat(5 - Math.max(0, Math.min(5, r.rating || 5)));
            const date = r.createdAt ? new Date(r.createdAt).toLocaleDateString("en-US", { month: "short", day: "numeric", year: "numeric" }) : "";
            const content = r.content.length > 160 ? r.content.slice(0, 157) + "…" : r.content;
            return `
            <div class="review-card-fx">
                <div class="review-header-fx">
                    <div class="review-avatar-fx">${initials}</div>
                    <div class="review-meta-fx">
                        <div class="review-name-fx">${r.userName || r.username || "Verified Buyer"}</div>
                        <div class="review-product-fx">${r.productName || ""}</div>
                        <div class="review-stars-fx">${stars}</div>
                    </div>
                    <div class="review-date-fx">${date}</div>
                </div>
                <p class="review-content-fx">"${content}"</p>
            </div>`;
        }).join("");
    } catch {
        grid.innerHTML = "<p style=\"text-align:center;grid-column:1/-1;color:#475569;\">Could not load reviews.</p>";
    }
}

function safeJsonParse(str, fallback) {
    try { return JSON.parse(str) || fallback; } catch { return fallback; }
}

function parseImageUrls(raw) {
    if (!raw) return [];
    if (Array.isArray(raw)) return raw.filter(Boolean);
    if (typeof raw !== "string") return [];

    const value = raw.trim();
    if (!value) return [];

    try {
        const parsed = JSON.parse(value);
        if (Array.isArray(parsed)) return parsed.filter(Boolean);
        if (typeof parsed === "string" && parsed.trim()) return [parsed.trim()];
    } catch {
        // Continue fallback parsing.
    }

    if (value.includes(",")) {
        return value.split(",").map((x) => x.trim().replace(/^["']|["']$/g, "")).filter(Boolean);
    }

    return [value.replace(/^["']|["']$/g, "")];
}
