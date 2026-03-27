function safeJsonParse(str, fallback) {
    try { return JSON.parse(str) || fallback; } catch { return fallback; }
}

function updateDetailCartBadge() {
    const cart = getCartItems();
    const badge = document.getElementById("cart-badge");
    if (badge) badge.textContent = cart.reduce((s, i) => s + (i.quantity || 1), 0);
}

async function loadReviews(pid) {
    const list = document.getElementById("reviews-list");
    try {
        const reviews = await apiJson(`/reviews/product/${pid}`);
        if (!reviews.length) {
            list.innerHTML = "<p style=\"color:var(--muted);\">No reviews yet.</p>";
            return;
        }
        const avg = (reviews.reduce((s, r) => s + r.rating, 0) / reviews.length).toFixed(1);
        list.innerHTML = `<p style="margin-bottom:0.6rem;"><strong>Average ${avg}/5</strong> (${reviews.length} reviews)</p>` +
            reviews.map((r) => `
                <div class="review-card">
                    <div style="display:flex;justify-content:space-between;">
                        <strong>Verified buyer</strong>
                        <span>${"\u2605".repeat(r.rating)}${"\u2606".repeat(5 - r.rating)}</span>
                    </div>
                    <p style="margin-top:0.35rem;">${r.content}</p>
                    <small style="color:var(--muted);">${new Date(r.createdAt).toLocaleDateString()}</small>
                </div>`).join("");
    } catch {
        list.innerHTML = "";
    }
}

async function loadRelated(pid) {
    const container = document.getElementById("related-products");
    try {
        const products = await apiJson(`/products/${pid}/related`);
        if (!products.length) {
            container.innerHTML = "<p style=\"color:var(--muted);\">No related products.</p>";
            return;
        }
        container.innerHTML = products.map((p) => {
            const imgs = parseImageUrls(p.imageUrls);
            const imgSrc = imgs.length ? imgs[0] : `https://via.placeholder.com/200x200?text=${encodeURIComponent(p.name)}`;
            const price = p.discountedPrice || p.price;
            return `<a href="product-detail.html?id=${p.id}" class="card" style="text-decoration:none;color:inherit;">
                <img src="${imgSrc}" alt="${p.name}" style="width:100%;height:140px;object-fit:cover;" onerror="this.src='https://via.placeholder.com/200x140'">
                <div class="card-body" style="padding:0.8rem;">
                    <h4 style="font-size:0.9rem;margin-bottom:0.22rem;">${p.name}</h4>
                    <p style="color:var(--blue-600);font-weight:800;">$${price.toLocaleString()}</p>
                </div>
            </a>`;
        }).join("");
    } catch {
        container.innerHTML = "";
    }
}

async function initProductDetailPage() {
    const params = new URLSearchParams(location.search);
    const productId = params.get("id");
    if (!productId) {
        location.href = getHomeUrl();
        return;
    }

    try {
        const p = await apiJson(`/products/${productId}`);
        document.title = `${p.name} - PhoneStore`;

        const imgs = parseImageUrls(p.imageUrls);
        const imgSrc = imgs.length ? imgs[0] : `https://via.placeholder.com/400x400?text=${encodeURIComponent(p.name)}`;
        const colors = safeJsonParse(p.colors, []);
        const storages = safeJsonParse(p.storageOptions, []);
        const specs = safeJsonParse(p.specifications, {});

        const priceHtml = p.discountedPrice
            ? `<span class="price-original">$${p.price.toLocaleString()}</span> <span class="price-discounted" style="font-size:1.4rem;">$${p.discountedPrice.toLocaleString()}</span>`
            : `<span style="font-size:1.4rem;font-weight:800;color:var(--blue-600);">$${p.price.toLocaleString()}</span>`;

        document.getElementById("product-detail-container").innerHTML = `
            <div class="detail-grid">
                <div>
                    <img src="${imgSrc}" alt="${p.name}" class="product-image-main" onerror="this.src='https://via.placeholder.com/400x400?text=${encodeURIComponent(p.name)}'">
                </div>
                <div>
                    <small style="text-transform:uppercase;color:var(--blue-600);font-weight:800;">${p.brand}</small>
                    <h1 style="margin:0.4rem 0 0.8rem;">${p.name}</h1>
                    <div style="margin:0.7rem 0;">${priceHtml}</div>
                    <p style="line-height:1.7;color:var(--muted);">${p.description}</p>

                    ${colors.length ? `<div style="margin-top:0.8rem;"><strong>Colors:</strong> ${colors.map((c) => `<span style="display:inline-block;margin:0.2rem;padding:0.22rem 0.68rem;border:1px solid var(--border);border-radius:999px;font-size:0.84rem;">${c}</span>`).join("")}</div>` : ""}
                    ${storages.length ? `<div style="margin-top:0.7rem;"><strong>Storage:</strong> ${storages.map((s) => `<span style="display:inline-block;margin:0.2rem;padding:0.22rem 0.68rem;border:1px solid var(--border);border-radius:999px;font-size:0.84rem;">${s}</span>`).join("")}</div>` : ""}

                    <p style="margin-top:0.7rem;"><strong>Stock:</strong> ${p.stock > 0 ? `<span style="color:var(--success);">${p.stock} available</span>` : `<span style="color:var(--danger);">Out of stock</span>`}</p>

                    <button class="btn btn-primary" style="margin-top:1rem;width:auto;padding:0.75rem 1.4rem;" onclick='addToCart(${JSON.stringify({ id: p.id, name: p.name, price: p.discountedPrice || p.price, imageUrls: p.imageUrls })})' ${p.stock === 0 ? "disabled" : ""}>
                        Add to Cart
                    </button>
                </div>
            </div>

            ${Object.keys(specs).length ? `
            <div class="card" style="padding:1rem;margin-top:1rem;">
                <h3>Technical Specs</h3>
                <table class="spec-table">
                    ${Object.entries(specs).map(([k, v]) => `<tr><td>${k}</td><td>${v}</td></tr>`).join("")}
                </table>
            </div>` : ""}
        `;

        await loadReviews(productId);
        await loadRelated(productId);
        if (localStorage.getItem("token")) document.getElementById("add-review-section").style.display = "block";

        document.getElementById("review-form").addEventListener("submit", async (e) => {
            e.preventDefault();
            const rating = parseInt(document.getElementById("review-rating").value, 10);
            const content = document.getElementById("review-content").value.trim();
            try {
                const data = await apiJson("/reviews", {
                    method: "POST",
                    body: JSON.stringify({ productId: parseInt(productId, 10), rating, content })
                });
                alert(data.message || "Review submitted.");
                document.getElementById("review-content").value = "";
            } catch (error) {
                alert(error.message || "Submit review failed.");
            }
        });
    } catch {
        document.getElementById("product-detail-container").innerHTML = "<p style=\"text-align:center;margin-top:4rem;\">Product not found.</p>";
    }

    updateDetailCartBadge();
}

document.addEventListener("DOMContentLoaded", initProductDetailPage);
