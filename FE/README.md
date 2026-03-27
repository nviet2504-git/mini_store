# FE Structure

Frontend is organized for incremental growth:

- `css/`
- Shared styles and design tokens.

- `js/api.js`
- Shared HTTP + auth headers + route/path helpers.

- `js/app.js`
- Shared storefront behaviors (products list, search, cart UI, navbar).

- `js/auth.js`
- Shared auth/profile form actions.

- `js/pages/`
- Page-level scripts to keep HTML cleaner and scale features by page.
- `profile.page.js`
- `checkout.page.js`
- `product-detail.page.js`
- `admin.dashboard.page.js`

- `pages/`
- Route-level HTML files.

## Rule For New Features

1. Keep reusable logic in `js/api.js`, `js/app.js`, or new `js/services/*.js`.
2. Put per-page logic in `js/pages/<name>.page.js`.
3. Keep HTML mostly markup-only (minimal inline JS).
