async function handleLogin(event) {
    event.preventDefault();

    const username = document.getElementById("username").value.trim();
    const password = document.getElementById("password").value;
    const errorMsg = document.getElementById("error-msg");
    const btn = event.target.querySelector("button[type=submit]");
    btn.disabled = true;
    btn.textContent = "Signing in...";

    try {
        const data = await apiJson("/auth/login", {
            method: "POST",
            body: JSON.stringify({ username, password })
        });

        localStorage.setItem("token", data.token);
        localStorage.setItem("username", data.user.username);
        localStorage.setItem("role", data.user.role);
        localStorage.setItem("user", JSON.stringify(data.user));

        const guestCart = getGuestCartItems();
        const userCart = getCartItems();
        const mergedCart = mergeCartItems(userCart, guestCart);
        saveCartItems(mergedCart);

        if (guestCart.length) {
            await apiJson("/cart/sync", {
                method: "POST",
                body: JSON.stringify(guestCart.map((i) => ({ productId: i.id, quantity: i.quantity || 1 })))
            }).catch(() => {});
            clearGuestCartItems();
        }

        const next = new URLSearchParams(location.search).get("next") || getHomeUrl();
        window.location.href = next;
    } catch (error) {
        errorMsg.textContent = error.message || "Login failed.";
    } finally {
        btn.disabled = false;
        btn.textContent = "Login";
    }
}

async function handleRegister(event) {
    event.preventDefault();

    const fullName = document.getElementById("fullname").value.trim();
    const email = document.getElementById("email").value.trim();
    const username = document.getElementById("username").value.trim();
    const phone = document.getElementById("phone")?.value.trim() || "";
    const password = document.getElementById("password").value;
    const errorMsg = document.getElementById("error-msg");
    const btn = event.target.querySelector("button[type=submit]");
    btn.disabled = true;
    btn.textContent = "Creating...";

    try {
        await apiJson("/auth/register", {
            method: "POST",
            body: JSON.stringify({ fullName, email, username, phone, password })
        });

        alert("Registration successful. Please login.");
        window.location.href = "login.html";
    } catch (error) {
        errorMsg.textContent = error.message || "Registration failed.";
    } finally {
        btn.disabled = false;
        btn.textContent = "Register";
    }
}

async function handleUpdateProfile(event) {
    event.preventDefault();

    const fullName = document.getElementById("update-fullname").value.trim();
    const email = document.getElementById("update-email").value.trim();
    const phone = document.getElementById("update-phone")?.value.trim() || "";
    const currentPassword = document.getElementById("update-current-password")?.value || "";
    const newPassword = document.getElementById("update-password")?.value || "";
    const btn = event.target.querySelector("button[type=submit]");
    btn.disabled = true;
    btn.textContent = "Saving...";

    try {
        const data = await apiJson("/auth/profile", {
            method: "PUT",
            body: JSON.stringify({ fullName, email, phone, currentPassword: currentPassword || null, newPassword: newPassword || null })
        });

        alert(data.message || "Profile updated.");
        const user = JSON.parse(localStorage.getItem("user")) || {};
        Object.assign(user, { fullName, email, phone });
        localStorage.setItem("user", JSON.stringify(user));
    } catch (error) {
        alert(error.message || "Profile update failed.");
    } finally {
        btn.disabled = false;
        btn.textContent = "Save Changes";
    }
}
