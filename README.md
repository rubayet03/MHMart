# MHMART

An e-commerce web application built with ASP.NET Core MVC and PostgreSQL.

> **Status:** Work in progress — initial setup and documentation complete; implementation underway.

---

## Tech Stack

- **Backend:** ASP.NET Core MVC (.NET 11), Entity Framework Core (Code-First), ASP.NET Core Identity
- **Frontend:** Razor Views (`.cshtml`), Bootstrap 5, Vanilla JS, Chart.js
- **Database:** PostgreSQL (`Npgsql`)
- **Architecture:** Thin Controllers → Service Layer → `ApplicationDbContext`

---

## Core Features (Planned)

- **Storefront:** Homepage with featured items, category navigation, product search/filtering, and product detail views.
- **Shopping Cart & Checkout:** Session-based cart, Cash on Delivery (COD) checkout with zone-based delivery fees (Inside/Outside Dhaka), and order confirmation.
- **Customer Account:** Registration, login, profile management, and order history with status tracking.
- **Admin Dashboard:** Summary metrics, interactive Weekly/Monthly/Yearly sales chart (Chart.js), product/category CRUD, and order status management.

---

## Setup (Local Development)

1. **Clone the repository**
   ```bash
   git clone [https://github.com/rubayet03/MHMart.git](https://github.com/rubayet03/MHMart.git)
   cd MHMart