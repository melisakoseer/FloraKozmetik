# Flora Kozmetik

An e-commerce web application for a cosmetics store, built with **ASP.NET Core MVC (.NET 8)**, **Entity Framework Core** and **MS SQL Server**.

This is my capstone project for the C# programme at Infotech Academy (2026). It is a work in progress — see the roadmap below.

## Features

- Product catalogue and product detail pages
- Shopping cart and order flow
- Favourites (wishlist)
- Deals / campaign products
- User registration and login with ASP.NET Core Identity
- Role-based admin panel for managing the store
- Seed data on first run

## Tech stack

| Layer | Technology |
| --- | --- |
| Backend | C#, ASP.NET Core MVC (.NET 8) |
| Data access | Entity Framework Core 8 (code-first migrations) |
| Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity (roles), cookies for the site, JWT for the API |
| API docs | Swagger (Swashbuckle) |
| Frontend | Razor views, HTML, CSS, JavaScript |

## Getting started

1. Clone the repository:
   ```bash
   git clone https://github.com/melisakoseer/FloraKozmetik.git
   ```
2. Set the connection string in `FloraKozmetik/appsettings.json`:
   ```json
   "ConnectionStrings": {
     "SqlConnection": "Server=localhost;Database=FloralKozmetikDB;Trusted_Connection=True;TrustServerCertificate=True"
   }
   ```
3. Create the database:
   ```bash
   cd FloraKozmetik
   dotnet ef database update
   ```
4. Run the app:
   ```bash
   dotnet run
   ```

## REST API

The project also exposes a REST API under `/api`, documented with Swagger at `/swagger` (Development only).
The website keeps using cookie authentication; the API uses **JWT bearer tokens**.

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| GET | `/api/products` | – | Product list with category, price range, sorting and paging |
| GET | `/api/products/{id}` | – | Product detail with related products |
| GET | `/api/products/deals` | – | Discounted products, highest discount first |
| POST | `/api/auth/register` | – | Create an account and receive a JWT |
| POST | `/api/auth/login` | – | Log in and receive a JWT (lockout after repeated failures) |
| GET | `/api/auth/me` | JWT | Current user's profile and roles |
| GET | `/api/cart` | JWT | Current cart with totals |
| POST | `/api/cart/items` | JWT | Add a product (stock-checked) |
| PUT | `/api/cart/items/{productId}` | JWT | Change quantity (0 removes the item) |
| DELETE | `/api/cart/items/{productId}` | JWT | Remove a product from the cart |
| DELETE | `/api/cart` | JWT | Empty the cart |
| GET | `/api/favorites` | JWT | Favourite products |
| PUT | `/api/favorites/{productId}` | JWT | Add to favourites (idempotent) |
| DELETE | `/api/favorites/{productId}` | JWT | Remove from favourites (idempotent) |
| GET | `/api/orders` | JWT | Order history |
| GET | `/api/orders/{id}` | JWT | Order detail |
| POST | `/api/orders` | JWT | Place an order from the cart (stock, address ownership and coupon checks, single transaction) |
| POST | `/api/orders/{id}/cancel` | JWT | Cancel a pending order and restore stock |
| GET | `/api/admin/products` | Admin | All products incl. inactive, with search and category filter |
| GET | `/api/admin/products/{id}` | Admin | Product with stock and status |
| POST | `/api/admin/products` | Admin | Create a product (validated category and discount price) |
| PUT | `/api/admin/products/{id}` | Admin | Update a product |
| PATCH | `/api/admin/products/{id}/stock` | Admin | Update stock only |
| POST | `/api/admin/products/{id}/image` | Admin | Upload an image (jpg/png/webp, max 2 MB) |
| DELETE | `/api/admin/products/{id}` | Admin | Deactivate; `?permanent=true` deletes only if the product has no orders |

To try protected endpoints in Swagger: call `login`, copy the `token`, click **Authorize** and paste it.

> The JWT signing key in `appsettings.Development.json` is for local development only. In production it should come from a secret store or environment variable.

## Screenshots

<!-- Add 2–3 screenshots here: home page, product page, admin panel -->

## Roadmap

- [x] REST API: products and JWT authentication
- [x] REST API: cart, favourites and orders
- [x] REST API: admin product management
- [ ] Unit tests
- [ ] Payment integration (test mode)

## Author

**Melisa Köseer** — [LinkedIn](https://www.linkedin.com/in/melisakoseer) · [GitHub](https://github.com/melisakoseer)
