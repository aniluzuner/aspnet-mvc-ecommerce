# Multi-Vendor E-Commerce (ASP.NET MVC)

![Multi-Vendor E-Commerce Preview](Content/Images/preview.png)

A multi-vendor e-commerce web application with separate customer, seller and admin areas.

## Features

- **Customers:** register and log in, browse products by category, filter and sort them (brand, price, rating, seller), use a cart and place orders.
- **Sellers:** apply for an account, add products with images and manage listings.
- **Admins:** approve or remove sellers and products, view sales statistics.

## Tech Stack

C#, ASP.NET MVC 5 (.NET Framework 4.7.2), Entity Framework 6 (Code First), SQL Server, JavaScript, jQuery, Bootstrap.

## Getting Started

Requirements: Visual Studio with the ASP.NET workload and SQL Server 2022 or later.

1. Clone the repository.
2. Restore `database.bak` as a database named `e-commerce`.
3. Update the `e-commerce` connection string in `Web.config` with your server name.
4. Open `eticaret.sln`, restore NuGet packages and run the project.

## Tests

Playwright + NUnit UI and API tests, with a GitHub Actions workflow in `.github/workflows/tests.yml`.
See [tests/Eticaret.E2ETests](tests/Eticaret.E2ETests/README.md) for local setup.

## Known Limitations

This is a learning project and is not production-ready:

- Admin credentials are hardcoded. (username= "admin", password= "admin")
