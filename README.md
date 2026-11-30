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
| Authentication | ASP.NET Core Identity (roles, cookie authentication) |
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

## Screenshots

<!-- Add 2–3 screenshots here: home page, product page, admin panel -->

## Roadmap

- [ ] REST API layer (ASP.NET Core Web API) for products, cart and orders
- [ ] Unit tests
- [ ] Payment integration (test mode)

## Author

**Melisa Köseer** — [LinkedIn](https://www.linkedin.com/in/melisakoseer) · [GitHub](https://github.com/melisakoseer)
