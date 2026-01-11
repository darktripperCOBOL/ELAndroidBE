using LiveListsServer.Data;
using LiveListsServer.Hubs;
using LiveListsServer.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL connection
var connectionString =
    "Host=217.154.248.171;Port=5432;Database=einkaufsliste_db;Username=server;Password=akrgjrbg434hergb4;Timeout=30;Command Timeout=30;Keepalive=10;Maximum Pool Size=100";

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// Add SignalR
builder.Services.AddSignalR();

// Add CORS to allow MAUI app connections
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.SetIsOriginAllowed(_ => true).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    });
});

var app = builder.Build();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseCors();

// Map SignalR hub
app.MapHub<ShoppingListHub>("/shoppinglisthub");

// REST API Endpoints

// Create a new list
app.MapPost(
    "/api/lists",
    async (AppDbContext db, [FromBody] CreateListRequest request) =>
    {
        var existingList = await db.ShoppingLists.FirstOrDefaultAsync(l => l.Key == request.Key);
        if (existingList != null)
        {
            return Results.Conflict(new { error = "List key already exists" });
        }

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var list = new ShoppingList
        {
            Key = request.Key,
            Name = request.Name,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(90),
        };

        db.ShoppingLists.Add(list);
        await db.SaveChangesAsync();

        return Results.Ok(list);
    }
);

// Get list by key
app.MapGet(
    "/api/lists/{key}",
    async (AppDbContext db, string key, [FromQuery] string password) =>
    {
        var list = await db
            .ShoppingLists.Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Key == key);

        if (list == null || list.ExpiresAt < DateTime.UtcNow)
        {
            return Results.NotFound(new { error = "List not found or expired" });
        }

        if (!BCrypt.Net.BCrypt.Verify(password, list.PasswordHash))
        {
            return Results.Unauthorized();
        }

        return Results.Ok(list);
    }
);

// Check if key exists
app.MapGet(
    "/api/lists/{key}/exists",
    async (AppDbContext db, string key) =>
    {
        var exists = await db.ShoppingLists.AnyAsync(l =>
            l.Key == key && l.ExpiresAt >= DateTime.UtcNow
        );
        return Results.Ok(exists);
    }
);

// Add item to list
app.MapPost(
    "/api/lists/{key}/items",
    async (AppDbContext db, string key, [FromBody] AddItemRequest request) =>
    {
        var list = await db.ShoppingLists.FirstOrDefaultAsync(l => l.Key == key);

        if (list == null || list.ExpiresAt < DateTime.UtcNow)
        {
            return Results.NotFound(new { error = "List not found or expired" });
        }

        var item = new ShoppingItem
        {
            ShoppingListId = list.Id,
            Text = request.Text,
            IsChecked = false,
            CreatedAt = DateTime.UtcNow,
        };

        db.ShoppingItems.Add(item);
        await db.SaveChangesAsync();

        return Results.Ok(item);
    }
);

// Toggle item
app.MapPut(
    "/api/items/{clientId}/toggle",
    async (AppDbContext db, Guid clientId) =>
    {
        var item = await db.ShoppingItems.FirstOrDefaultAsync(i => i.ClientId == clientId);

        if (item == null)
        {
            return Results.NotFound(new { error = "Item not found" });
        }

        item.IsChecked = !item.IsChecked;
        await db.SaveChangesAsync();

        return Results.Ok(item);
    }
);

// Remove item
app.MapDelete(
    "/api/items/{clientId}",
    async (AppDbContext db, Guid clientId) =>
    {
        var item = await db.ShoppingItems.FirstOrDefaultAsync(i => i.ClientId == clientId);

        if (item == null)
        {
            return Results.NotFound(new { error = "Item not found" });
        }

        db.ShoppingItems.Remove(item);
        await db.SaveChangesAsync();

        return Results.NoContent();
    }
);

// Clear list
app.MapDelete(
    "/api/lists/{key}/items",
    async (AppDbContext db, string key) =>
    {
        var list = await db
            .ShoppingLists.Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Key == key);

        if (list == null)
        {
            return Results.NotFound(new { error = "List not found" });
        }

        db.ShoppingItems.RemoveRange(list.Items);
        await db.SaveChangesAsync();

        return Results.NoContent();
    }
);

app.Run();

// Request DTOs
record CreateListRequest(string Key, string Name, string Password);

record AddItemRequest(string Text);
