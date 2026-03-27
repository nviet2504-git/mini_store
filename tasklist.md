# TASK LIST - PHONE ECOMMERCE (ASP.NET CORE 8)

## 0. Foundation
- [ ] Add `.gitignore` for `bin`, `obj`, logs, local secrets
- [ ] Add app settings validation for JWT and DB connection
- [ ] Add unified API response and error model

## 1. Authentication And Authorization
- [ ] User entity with unique username/email
- [ ] Register API with validation + BCrypt hash
- [ ] Login API with JWT generation
- [ ] Add role policy constants (Admin, Customer)
- [ ] Add current-user service to avoid repeated claim parsing
- [ ] Protect routes with role policies

## 2. Product Management
- [ ] Create product request/response DTOs
- [ ] Create product (Admin)
- [ ] Update product (Admin)
- [ ] Soft delete product (Admin)
- [ ] Hide/unhide product (Admin)
- [ ] Product detail (Public)
- [ ] Product list with filtering and sorting
- [ ] Add pagination to product list

## 3. User Profile
- [ ] Get profile
- [ ] Update profile
- [ ] Change password with old password verification
- [ ] Get my orders

## 4. Shopping Cart
- [ ] Add item to cart
- [ ] Update cart item quantity
- [ ] Remove item
- [ ] Get my cart
- [ ] Sync guest cart on login
- [ ] Enforce stock check during cart operations

## 5. Order Management
- [ ] Create order with stock validation
- [ ] Deduct stock in transaction
- [ ] Get order detail (owner or admin)
- [ ] Get my orders
- [ ] Get all orders (Admin)
- [ ] Update order status (Admin)
- [ ] Save order timeline logs
- [ ] Add status transition guard

## 6. Payment
- [ ] COD payment flow
- [ ] Payment status fields for future integration
- [ ] Stub integration points for VNPay/MoMo/ZaloPay

## 7. Reviews
- [ ] Create review (purchased user only)
- [ ] Approve review (Admin)
- [ ] Reject review (Admin)
- [ ] Delete review (Admin)
- [ ] Public approved review listing
- [ ] Average rating aggregation

## 8. Search
- [ ] Realtime suggestions endpoint
- [ ] Search by name, brand, storage, price range
- [ ] Add full-text search strategy note for phase 2

## 9. Admin Dashboard
- [ ] Revenue metrics (completed orders only)
- [ ] Total orders, total customers
- [ ] Low stock products
- [ ] Order status summary

## 10. Security And Middleware
- [ ] Global exception handling middleware
- [ ] Input validation middleware/pipeline
- [ ] CORS for FE domains
- [ ] Rate limiting
- [ ] Security headers and HTTPS redirection
- [ ] Audit log for admin actions

## 11. Testing
- [ ] Unit tests for AuthService
- [ ] Unit tests for ProductService
- [ ] Unit tests for OrderService
- [ ] Integration tests for auth + order flow

## 12. Deployment
- [ ] Build and publish
- [ ] Run migrations in target environment
- [ ] Seed admin and sample products
- [ ] Add basic health endpoint
