# SPECIFICATION - PHONE ECOMMERCE WEBSITE

## 1. Scope
Build a web-based phone ecommerce system with:
- Public storefront (products, search, detail, cart)
- Customer area (auth, profile, order history, reviews)
- Admin area (dashboard, products, orders, reviews, users)

## 2. Product Domain
Each product must support:
- Name, slug, brand, category
- Base price, optional discount price
- Stock quantity
- Color options, storage options
- Image gallery
- Description
- Technical specs (structured key/value)
- Publish state: Active, Hidden, Deleted (soft delete)

Business rules:
- Hidden and deleted products are not shown to customers
- Deleted products are kept for order history integrity
- Discounted price must be lower than base price when present
- Stock cannot go below zero

## 3. Customer Domain
Registration:
- Username
- Email
- Password
- Full name
- Phone

Authentication:
- JWT access token
- Role claim (Admin or Customer)
- Optional refresh token (phase 2)

Profile:
- View profile
- Update profile
- Change password
- View own orders

## 4. Cart Domain
- Guest cart stored in localStorage
- Logged-in cart stored in database
- On login, merge guest cart into user cart
- Merge rule: same product increments quantity
- Quantity must be >= 1 and limited by stock

## 5. Order Domain
Create order with:
- List of items (productId, quantity)
- Shipping address
- Contact number
- Notes (optional)
- Payment method

Order status workflow:
- Pending
- Processing
- Shipping
- Completed
- Cancelled
- Refunded

Business rules:
- Validate stock before creating order
- Deduct stock atomically
- Save order items snapshot price
- Track status timeline log for each status change

## 6. Payment Domain
MVP:
- COD only

Optional phase 2:
- VNPay
- MoMo
- ZaloPay

## 7. Review Domain
- Customer can review only purchased products
- Rating range 1-5
- Content text required
- Optional review images
- Moderation states: Pending, Approved, Rejected
- Public page shows approved reviews only

## 8. Search And Discovery
- Product listing filters: brand, price range, storage
- Sorting: newest, price asc, price desc, name
- Realtime suggestions by product name
- Related products by brand/category

## 9. Admin Domain
Admin modules:
- Dashboard
- Products
- Orders
- Reviews
- Users

Dashboard KPIs:
- Total orders
- Revenue (completed orders)
- New customers
- Low-stock products
- Order status distribution

## 10. Security And Reliability
- JWT authentication and role-based authorization
- BCrypt password hashing
- Protect all admin endpoints
- Centralized error handling middleware
- CORS policy for FE
- Request validation (FluentValidation)
- Rate limiting (recommended)
- Audit logging for sensitive admin actions (recommended)

## 11. API And Data Design Standards
- Use request/response DTOs, do not expose EF entities directly
- Pagination for list endpoints
- Consistent error response shape
- DB constraints:
- unique index on username
- unique index on email
- indexes for frequently filtered columns (brand, status, createdAt)

## 12. Frontend Standards
- Responsive desktop + mobile
- Shared API helper for fetch, token, and error handling
- Shared style system (variables, components)
- Clear loading, empty, and error states

## 13. Out Of Scope (Current Phase)
- Multi-vendor
- Coupon engine
- Real-time stock reservation
- Full payment gateway integration
