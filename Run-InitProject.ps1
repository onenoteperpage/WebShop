# Create solution
dotnet new sln -n WebShop

# Create the Web (Razor Pages) project
dotnet new webapp -n WebShop.Web

# Create the API project
dotnet new webapi -n WebShop.Api

# Add both projects to the solution
dotnet sln add WebShop.Web/WebShop.Web.csproj
dotnet sln add WebShop.Api/WebShop.Api.csproj

# Add Npgsql + EF Core packages to both projects
dotnet add WebShop.Web package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add WebShop.Web package Microsoft.EntityFrameworkCore.Design
dotnet add WebShop.Web package Stripe.net

dotnet add WebShop.Api package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add WebShop.Api package Microsoft.EntityFrameworkCore.Design
dotnet add WebShop.Api package Stripe.net

# Optional: For both projects if you’ll scaffold EF migrations
dotnet tool install --global dotnet-ef
