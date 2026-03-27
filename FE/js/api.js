const BASE_URL = "http://localhost:5047/api";
const LEGACY_CART_KEY = "cart";
const GUEST_CART_KEY = "cart_guest";

function getAppBasePath() {
    const path = window.location.pathname;
    const lower = path.toLowerCase();

    if (lower.includes("/pages/admin/")) {
        return `${path.slice(0, lower.indexOf("/pages/admin/"))}/`;
    }

    if (lower.includes("/pages/")) {
        return `${path.slice(0, lower.indexOf("/pages/"))}/`;
    }

    if (lower.endsWith("/index.html")) {
        return path.slice(0, -"index.html".length);
    }

    if (path.endsWith("/")) {
        return path;
    }

    return `${path.slice(0, path.lastIndexOf("/") + 1)}`;
}

function getHomeUrl() {
    return getAppBasePath();
}

function getPageUrl(pageRelativePath) {
    return `${getAppBasePath()}pages/${pageRelativePath}`;
}

function getAdminPageUrl(pageFileName) {
    return `${getAppBasePath()}pages/admin/${pageFileName}`;
}

function goHome() {
    window.location.href = getHomeUrl();
}

function getToken() {
    return localStorage.getItem("token");
}

function getTokenPayload() {
    const token = getToken();
    if (!token) return null;

    try {
        const payload = token.split(".")[1];
        return JSON.parse(atob(payload));
    } catch {
        return null;
    }
}

function getAuthHeaders(includeJson = true) {
    const headers = {};
    const token = getToken();

    if (includeJson) {
        headers["Content-Type"] = "application/json";
    }

    if (token) {
        headers["Authorization"] = `Bearer ${token}`;
    }

    return headers;
}

function buildQueryString(params = {}) {
    const query = new URLSearchParams(
        Object.entries(params).filter(([, value]) => value !== undefined && value !== null && value !== "")
    );

    const result = query.toString();
    return result ? `?${result}` : "";
}

async function apiFetch(endpoint, options = {}) {
    const response = await fetch(`${BASE_URL}${endpoint}`, {
        ...options,
        headers: {
            ...getAuthHeaders(false),
            ...(options.headers || {})
        }
    });

    if (response.status === 401) {
        throw new Error("Unauthorized");
    }

    return response;
}

async function apiJson(endpoint, options = {}) {
    const headers = {
        ...getAuthHeaders(true),
        ...(options.headers || {})
    };

    const response = await apiFetch(endpoint, {
        ...options,
        headers
    });

    const contentType = response.headers.get("content-type") || "";
    const data = contentType.includes("application/json") ? await response.json() : null;

    if (!response.ok) {
        const message = data?.message || "Request failed.";
        throw new Error(message);
    }

    return data;
}

function getCurrentUser() {
    try {
        return JSON.parse(localStorage.getItem("user")) || {};
    } catch {
        return {};
    }
}

function requireAuth(redirectPath = "login.html") {
    if (!getToken()) {
        window.location.href = redirectPath;
        return false;
    }

    return true;
}

function getCurrentCartKey() {
    const token = getToken();
    if (!token) return GUEST_CART_KEY;

    const payload = getTokenPayload();
    const userId = payload?.sub;
    const role = localStorage.getItem("role") || payload?.role || "User";
    const username = localStorage.getItem("username") || payload?.unique_name || "";
    const identity = userId || username || "unknown";
    return `cart_user_${role}_${identity}`;
}

function migrateLegacyCartIfNeeded() {
    const legacy = localStorage.getItem(LEGACY_CART_KEY);
    if (!legacy) return;

    if (!localStorage.getItem(GUEST_CART_KEY)) {
        localStorage.setItem(GUEST_CART_KEY, legacy);
    }

    localStorage.removeItem(LEGACY_CART_KEY);
}

function getCartItemsFromKey(key) {
    try {
        return JSON.parse(localStorage.getItem(key)) || [];
    } catch {
        return [];
    }
}

function setCartItemsToKey(key, items) {
    localStorage.setItem(key, JSON.stringify(items || []));
}

function getCartItems() {
    migrateLegacyCartIfNeeded();
    return getCartItemsFromKey(getCurrentCartKey());
}

function saveCartItems(items) {
    setCartItemsToKey(getCurrentCartKey(), items);
}

function clearCartItems() {
    localStorage.removeItem(getCurrentCartKey());
}

function getGuestCartItems() {
    migrateLegacyCartIfNeeded();
    return getCartItemsFromKey(GUEST_CART_KEY);
}

function clearGuestCartItems() {
    localStorage.removeItem(GUEST_CART_KEY);
}

function mergeCartItems(baseItems, incomingItems) {
    const map = new Map();
    (baseItems || []).forEach((item) => map.set(item.id, { ...item }));
    (incomingItems || []).forEach((item) => {
        if (!map.has(item.id)) {
            map.set(item.id, { ...item, quantity: item.quantity || 1 });
            return;
        }
        const existing = map.get(item.id);
        existing.quantity = (existing.quantity || 1) + (item.quantity || 1);
        map.set(item.id, existing);
    });
    return Array.from(map.values());
}

document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll("[data-home-link='true']").forEach((el) => {
        el.setAttribute("href", getHomeUrl());
    });
});
