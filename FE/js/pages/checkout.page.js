function loadCheckoutCart() {
    const cart = getCartItems();
    const list = document.getElementById("order-items-list");
    let total = 0;

    if (!cart.length) {
        list.innerHTML = "<p>Your cart is empty. <a href=\"cart.html\" style=\"color:var(--blue-600);font-weight:700;\">Go to cart</a></p>";
        return;
    }

    list.innerHTML = cart.map((item) => {
        const sub = item.price * (item.quantity || 1);
        total += sub;
        return `<div style="display:flex;justify-content:space-between;padding:0.45rem 0;border-bottom:1px solid var(--border);">
            <span>${item.name} x${item.quantity || 1}</span>
            <strong>$${sub.toLocaleString()}</strong>
        </div>`;
    }).join("");

    document.getElementById("order-total").textContent = `$${total.toLocaleString()}`;
    const user = getCurrentUser();
    if (user.fullName) document.getElementById("co-name").value = user.fullName;
    if (user.phone) document.getElementById("co-phone").value = user.phone;
}

function startQrRedirect(paymentUrl) {
    document.getElementById("checkout-content").style.display = "none";
    document.getElementById("qr-redirect-notice").style.display = "block";

    const manualLink = document.getElementById("qr-manual-link");
    manualLink.href = paymentUrl;

    let count = 3;
    const countEl = document.getElementById("qr-countdown");
    const interval = setInterval(() => {
        count--;
        countEl.textContent = count;
        if (count <= 0) {
            clearInterval(interval);
            window.location.href = paymentUrl;
        }
    }, 1000);
}

async function submitCheckout(event) {
    event.preventDefault();
    if (!requireAuth("login.html?next=checkout.html")) return;

    const cart = getCartItems();
    if (!cart.length) {
        alert("Cart is empty.");
        return;
    }

    const btn = document.getElementById("place-order-btn");
    btn.disabled = true;
    btn.textContent = "Placing...";

    const paymentMethod = document.getElementById("co-payment").value;

    const payload = {
        shippingAddress: document.getElementById("co-address").value,
        contactNumber: document.getElementById("co-phone").value,
        notes: document.getElementById("co-notes").value,
        paymentMethod: paymentMethod,
        items: cart.map((i) => ({ productId: i.id, quantity: i.quantity || 1 }))
    };

    try {
        const order = await apiJson("/orders", {
            method: "POST",
            body: JSON.stringify(payload)
        });

        clearCartItems();

        if (paymentMethod === "QRCode") {
            // Create PayOS payment link and redirect
            btn.textContent = "Creating payment link...";
            const paymentLink = await apiJson(`/orders/${order.id}/payment-link`, {
                method: "POST"
            });
            startQrRedirect(paymentLink.paymentUrl);
        } else {
            // COD - show success
            document.getElementById("checkout-content").style.display = "none";
            document.getElementById("checkout-success").style.display = "block";
            document.getElementById("success-msg").textContent = `Order #${order.id} created. Payment: ${paymentMethod}.`;
        }
    } catch (error) {
        const errEl = document.getElementById("checkout-error");
        errEl.style.display = "block";
        errEl.textContent = error.message || "Failed to place order.";
    } finally {
        btn.disabled = false;
        btn.textContent = "Place Order";
    }
}

document.addEventListener("DOMContentLoaded", () => {
    const continueHome = document.getElementById("continue-home-link");
    if (continueHome) continueHome.href = getHomeUrl();
    document.querySelectorAll("[data-home-link='true']").forEach((el) => el.setAttribute("href", getHomeUrl()));
    document.getElementById("checkout-form").addEventListener("submit", submitCheckout);
    loadCheckoutCart();
});
