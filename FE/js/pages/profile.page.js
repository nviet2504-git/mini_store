async function initProfilePage() {
    if (!requireAuth("login.html")) return;

    try {
        const user = await apiJson("/auth/profile");
        document.getElementById("update-fullname").value = user.fullName || "";
        document.getElementById("update-email").value = user.email || "";
        document.getElementById("update-phone").value = user.phone || "";
        localStorage.setItem("user", JSON.stringify(user));
    } catch {
        const user = getCurrentUser();
        document.getElementById("update-fullname").value = user.fullName || "";
        document.getElementById("update-email").value = user.email || "";
        document.getElementById("update-phone").value = user.phone || "";
    }

    await loadMyOrders();
    updateProfileCartBadge();
}

async function loadMyOrders() {
    const container = document.getElementById("orders-container");
    try {
        const orders = await apiJson("/orders/my");
        if (!orders.length) {
            container.innerHTML = `<div class="card" style="padding:1rem;text-align:center;">No orders yet. <a href="${getHomeUrl()}" style="color:var(--blue-600);font-weight:700;">Start shopping</a></div>`;
            return;
        }

        container.innerHTML = orders.map((o) => `
            <div class="card" style="padding:1rem;">
                <div style="display:flex;justify-content:space-between;align-items:center;gap:0.8rem;flex-wrap:wrap;">
                    <div>
                        <strong>Order #${o.id}</strong>
                        <p style="margin-top:0.2rem;color:var(--muted);font-size:0.88rem;">${new Date(o.orderDate).toLocaleString()}</p>
                    </div>
                    <div style="text-align:right;">
                        <span class="badge ${o.status.toLowerCase()}">${o.status}</span>
                        <p style="margin-top:0.2rem;font-weight:800;">$${o.totalAmount.toLocaleString()}</p>
                    </div>
                </div>
                <div style="margin-top:0.7rem;border-top:1px solid var(--border);padding-top:0.7rem;">
                    ${(o.items || []).map((i) => `
                        <div style="display:flex;justify-content:space-between;font-size:0.9rem;padding:0.2rem 0;">
                            <span>${i.productName} x${i.quantity}</span>
                            <span>$${(i.unitPrice * i.quantity).toLocaleString()}</span>
                        </div>`).join("")}
                </div>
            </div>`).join("");
    } catch {
        container.innerHTML = "<p style=\"color:var(--danger);\">Could not load orders.</p>";
    }
}

function logoutFromProfile() {
    ["token", "role", "username", "user"].forEach((k) => localStorage.removeItem(k));
    goHome();
}

function updateProfileCartBadge() {
    const cart = getCartItems();
    const total = cart.reduce((s, i) => s + (i.quantity || 1), 0);
    const badge = document.getElementById("cart-badge");
    if (badge) badge.textContent = total;
}

document.addEventListener("DOMContentLoaded", initProfilePage);
