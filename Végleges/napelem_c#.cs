using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using MySql.Data.MySqlClient;
using System.Text.Json;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors();

var connectionString = "Server=localhost;Database=SolarSystem;Uid=root;Pwd=change_me;";

var app = builder.Build();
app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

// Felhasználó kezelés
app.MapGet("/api/users", async () => {
    var users = new List<object>();
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    var command = new MySqlCommand("SELECT user_id, username, role, full_name, email FROM Users", connection);
    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        users.Add(new {
            user_id = reader.GetInt32(0),
            username = reader.GetString(1),
            role = reader.GetString(2),
            full_name = reader.GetString(3),
            email = reader.GetString(4)
        });
    }
    return Results.Json(users);
});

app.MapPost("/api/users", async (HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    var command = new MySqlCommand(
        "INSERT INTO Users (username, password_hash, role, full_name, email) VALUES (@username, @password, @role, @fullname, @email)",
        connection
    );
    command.Parameters.AddWithValue("@username", body.GetProperty("username").GetString());
    command.Parameters.AddWithValue("@password", BCrypt.Net.BCrypt.HashPassword("default123"));
    command.Parameters.AddWithValue("@role", body.GetProperty("role").GetString());
    command.Parameters.AddWithValue("@fullname", body.GetProperty("full_name").GetString());
    command.Parameters.AddWithValue("@email", body.GetProperty("email").GetString());
    
    await command.ExecuteNonQueryAsync();
    return Results.Ok();
});

// Alkartész kezelés
app.MapGet("/api/components", async () => {
    var components = new List<object>();
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    var command = new MySqlCommand(
        @"SELECT c.component_id, c.name, cat.name as category, c.unit_price, c.max_per_shelf 
          FROM Components c 
          JOIN Categories cat ON c.category_id = cat.category_id", 
        connection
    );
    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        components.Add(new {
            component_id = reader.GetInt32(0),
            name = reader.GetString(1),
            category = reader.GetString(2),
            unit_price = reader.GetDecimal(3),
            max_per_shelf = reader.GetInt32(4)
        });
    }
    return Results.Json(components);
});

app.MapPost("/api/components", async (HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    var command = new MySqlCommand(
        "INSERT INTO Components (name, category_id, unit_price, max_per_shelf) VALUES (@name, @category, @price, @max)",
        connection
    );
    command.Parameters.AddWithValue("@name", body.GetProperty("name").GetString());
    command.Parameters.AddWithValue("@category", body.GetProperty("category_id").GetInt32());
    command.Parameters.AddWithValue("@price", body.GetProperty("unit_price").GetDecimal());
    command.Parameters.AddWithValue("@max", body.GetProperty("max_per_shelf").GetInt32());
    
    await command.ExecuteNonQueryAsync();
    return Results.Ok();
});

// Raktár kezelés
app.MapGet("/api/inventory", async () => {
    var inventory = new List<object>();
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    var command = new MySqlCommand(
        @"SELECT i.inventory_id, c.name, s.shelf_code, i.quantity, c.max_per_shelf 
          FROM Inventory i 
          JOIN Components c ON i.component_id = c.component_id 
          JOIN Shelves s ON i.shelf_id = s.shelf_id", 
        connection
    );
    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        inventory.Add(new {
            inventory_id = reader.GetInt32(0),
            component_name = reader.GetString(1),
            shelf_code = reader.GetString(2),
            quantity = reader.GetInt32(3),
            max_per_shelf = reader.GetInt32(4)
        });
    }
    return Results.Json(inventory);
});

// Projektek kezelése
app.MapGet("/api/projects", async () => {
    var projects = new List<object>();
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();
    var command = new MySqlCommand(
        @"SELECT p.project_id, p.location, p.description, p.status, p.estimated_hours, p.total_cost,
                 c.name as customer_name, u.full_name as specialist_name
          FROM Projects p
          LEFT JOIN Customers c ON p.customer_id = c.customer_id
          LEFT JOIN Users u ON p.specialist_id = u.user_id",
        connection
    );

    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        projects.Add(new {
            project_id = reader.GetInt32(0),
            location = reader.GetString(1),
            description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
            status = reader.GetString(3),
            estimated_hours = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4),
            total_cost = reader.IsDBNull(5) ? 0 : reader.GetDecimal(5),
            customer_name = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
            specialist_name = reader.IsDBNull(7) ? string.Empty : reader.GetString(7)
        });
    }

    return Results.Json(projects);
});

app.MapPost("/api/projects", async (HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        @"INSERT INTO Projects (customer_id, specialist_id, location, description, status, estimated_hours, total_cost)
          VALUES (@customer, @specialist, @location, @description, 'New', @hours, @cost)",
        connection
    );

    command.Parameters.AddWithValue("@customer", body.GetProperty("customer_id").GetInt32());
    command.Parameters.AddWithValue("@specialist", body.GetProperty("specialist_id").GetInt32());
    command.Parameters.AddWithValue("@location", body.GetProperty("location").GetString());
    command.Parameters.AddWithValue("@description", body.GetProperty("description").GetString() ?? string.Empty);
    command.Parameters.AddWithValue("@hours", body.GetProperty("estimated_hours").GetDecimal());
    command.Parameters.AddWithValue("@cost", body.GetProperty("total_cost").GetDecimal());

    await command.ExecuteNonQueryAsync();
    return Results.Ok();
});

// Ügyfelek kezelése
app.MapGet("/api/customers", async () => {
    var customers = new List<object>();
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand("SELECT customer_id, name, email, phone, address FROM Customers", connection);
    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        customers.Add(new {
            customer_id = reader.GetInt32(0),
            name = reader.GetString(1),
            email = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
            phone = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
            address = reader.IsDBNull(4) ? string.Empty : reader.GetString(4)
        });
    }

    return Results.Json(customers);
});

app.MapPost("/api/customers", async (HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        "INSERT INTO Customers (name, email, phone, address, created_by) VALUES (@name, @email, @phone, @address, 1)",
        connection
    );

    command.Parameters.AddWithValue("@name", body.GetProperty("name").GetString());
    command.Parameters.AddWithValue("@email", body.GetProperty("email").GetString());
    command.Parameters.AddWithValue("@phone", body.GetProperty("phone").GetString());
    command.Parameters.AddWithValue("@address", body.GetProperty("address").GetString());

    await command.ExecuteNonQueryAsync();
    return Results.Ok();
});

// Projekt alkatrészek
app.MapGet("/api/project-components/{projectId}", async (int projectId) => {
    var components = new List<object>();
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        @"SELECT pc.project_component_id, c.name, pc.quantity_needed, pc.status, c.unit_price
          FROM ProjectComponents pc
          JOIN Components c ON pc.component_id = c.component_id
          WHERE pc.project_id = @projectId",
        connection
    );
    command.Parameters.AddWithValue("@projectId", projectId);

    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        components.Add(new {
            project_component_id = reader.GetInt32(0),
            name = reader.GetString(1),
            quantity_needed = reader.GetInt32(2),
            status = reader.GetString(3),
            unit_price = reader.GetDecimal(4)
        });
    }

    return Results.Json(components);
});

app.MapPost("/api/project-components", async (HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        "INSERT INTO ProjectComponents (project_id, component_id, quantity_needed) VALUES (@project, @component, @quantity)",
        connection
    );

    command.Parameters.AddWithValue("@project", body.GetProperty("project_id").GetInt32());
    command.Parameters.AddWithValue("@component", body.GetProperty("component_id").GetInt32());
    command.Parameters.AddWithValue("@quantity", body.GetProperty("quantity_needed").GetInt32());

    await command.ExecuteNonQueryAsync();
    return Results.Ok();
});

// Beszerzések
app.MapGet("/api/purchases", async () => {
    var purchases = new List<object>();
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        @"SELECT p.purchase_id, c.name, p.quantity_ordered, p.unit_price, p.ordered_at, p.received_at
          FROM Purchases p
          JOIN Components c ON p.component_id = c.component_id",
        connection
    );

    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        purchases.Add(new {
            purchase_id = reader.GetInt32(0),
            component_name = reader.GetString(1),
            quantity_ordered = reader.GetInt32(2),
            unit_price = reader.GetDecimal(3),
            ordered_at = reader.GetDateTime(4),
            received_at = reader.IsDBNull(5) ? (DateTime?)null : reader.GetDateTime(5)
        });
    }

    return Results.Json(purchases);
});

app.MapPost("/api/purchases", async (HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        "INSERT INTO Purchases (component_id, quantity_ordered, unit_price, ordered_by) VALUES (@component, @quantity, @price, 1)",
        connection
    );

    command.Parameters.AddWithValue("@component", body.GetProperty("component_id").GetInt32());
    command.Parameters.AddWithValue("@quantity", body.GetProperty("quantity_ordered").GetInt32());
    command.Parameters.AddWithValue("@price", body.GetProperty("unit_price").GetDecimal());

    await command.ExecuteNonQueryAsync();
    return Results.Ok();
});

// Készlet mozgatása
app.MapPost("/api/inventory/move", async (HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        @"UPDATE Inventory SET quantity = quantity + @quantity
          WHERE component_id = @component AND shelf_id = @shelf",
        connection
    );

    command.Parameters.AddWithValue("@component", body.GetProperty("component_id").GetInt32());
    command.Parameters.AddWithValue("@shelf", body.GetProperty("shelf_id").GetInt32());
    command.Parameters.AddWithValue("@quantity", body.GetProperty("quantity").GetInt32());

    await command.ExecuteNonQueryAsync();
    return Results.Ok();
});

// Projekt státusz frissítés és naplózás
app.MapPut("/api/projects/{id}/status", async (int id, HttpContext context) => {
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(context.Request.Body);
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var newStatus = body.GetProperty("status").GetString() ?? "New";
    var notes = body.TryGetProperty("notes", out var notesElement) ? notesElement.GetString() ?? string.Empty : string.Empty;

    var updateCommand = new MySqlCommand(
        "UPDATE Projects SET status = @status WHERE project_id = @id",
        connection
    );
    updateCommand.Parameters.AddWithValue("@status", newStatus);
    updateCommand.Parameters.AddWithValue("@id", id);
    await updateCommand.ExecuteNonQueryAsync();

    var logCommand = new MySqlCommand(
        "INSERT INTO ProjectStatusLog (project_id, status, changed_by, notes) VALUES (@project, @status, 1, @notes)",
        connection
    );
    logCommand.Parameters.AddWithValue("@project", id);
    logCommand.Parameters.AddWithValue("@status", newStatus);
    logCommand.Parameters.AddWithValue("@notes", notes);
    await logCommand.ExecuteNonQueryAsync();

    return Results.Ok();
});

// Alkatrész foglalás projekthez
app.MapPost("/api/projects/{projectId}/reserve-components", async (int projectId) => {
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var componentsCommand = new MySqlCommand(
        @"SELECT pc.project_component_id, pc.component_id, pc.quantity_needed
          FROM ProjectComponents pc
          WHERE pc.project_id = @projectId AND pc.status = 'pending'",
        connection
    );
    componentsCommand.Parameters.AddWithValue("@projectId", projectId);

    var componentsToReserve = new List<(int projectComponentId, int componentId, int quantityNeeded)>();
    using (var reader = await componentsCommand.ExecuteReaderAsync()) {
        while (await reader.ReadAsync()) {
            componentsToReserve.Add((
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2)
            ));
        }
    }

    foreach (var (projectComponentId, componentId, quantityNeeded) in componentsToReserve) {
        var inventoryCommand = new MySqlCommand(
            @"SELECT TOP 1 inventory_id, quantity
              FROM Inventory
              WHERE component_id = @componentId AND quantity > 0
              ORDER BY quantity DESC",
            connection
        );
        inventoryCommand.Parameters.AddWithValue("@componentId", componentId);

        int? inventoryId = null;
        int availableQuantity = 0;
        using (var inventoryReader = await inventoryCommand.ExecuteReaderAsync()) {
            if (await inventoryReader.ReadAsync()) {
                inventoryId = inventoryReader.GetInt32(0);
                availableQuantity = inventoryReader.GetInt32(1);
            }
        }

        if (inventoryId.HasValue && availableQuantity > 0) {
            var reservedQuantity = Math.Min(quantityNeeded, availableQuantity);

            var reserveCommand = new MySqlCommand(
                @"INSERT INTO ReservedComponents (project_component_id, inventory_id, quantity_reserved)
                  VALUES (@projectComponent, @inventory, @quantity)",
                connection
            );
            reserveCommand.Parameters.AddWithValue("@projectComponent", projectComponentId);
            reserveCommand.Parameters.AddWithValue("@inventory", inventoryId.Value);
            reserveCommand.Parameters.AddWithValue("@quantity", reservedQuantity);
            await reserveCommand.ExecuteNonQueryAsync();

            var updateInventoryCommand = new MySqlCommand(
                "UPDATE Inventory SET quantity = quantity - @quantity WHERE inventory_id = @inventory",
                connection
            );
            updateInventoryCommand.Parameters.AddWithValue("@quantity", reservedQuantity);
            updateInventoryCommand.Parameters.AddWithValue("@inventory", inventoryId.Value);
            await updateInventoryCommand.ExecuteNonQueryAsync();

            var updateComponentCommand = new MySqlCommand(
                "UPDATE ProjectComponents SET status = 'reserved' WHERE project_component_id = @id",
                connection
            );
            updateComponentCommand.Parameters.AddWithValue("@id", projectComponentId);
            await updateComponentCommand.ExecuteNonQueryAsync();
        }
    }

    return Results.Ok();
});

// Optimalizált raktári útvonal
app.MapGet("/api/projects/{projectId}/optimal-route", async (int projectId) => {
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        @"SELECT DISTINCT s.shelf_id, s.shelf_code, s.row_no AS row, s.col_no AS col, s.level_no AS level, c.name as component_name, rc.quantity_reserved
          FROM ReservedComponents rc
          JOIN ProjectComponents pc ON rc.project_component_id = pc.project_component_id
          JOIN Inventory i ON rc.inventory_id = i.inventory_id
          JOIN Shelves s ON i.shelf_id = s.shelf_id
          JOIN Components c ON pc.component_id = c.component_id
          WHERE pc.project_id = @projectId AND rc.released_at IS NULL
          ORDER BY s.row_no, s.col_no, s.level_no",
        connection
    );
    command.Parameters.AddWithValue("@projectId", projectId);

    var routePoints = new List<RoutePoint>();
    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        routePoints.Add(new RoutePoint(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetInt32(2),
            reader.GetInt32(3),
            reader.GetInt32(4),
            reader.GetString(5),
            reader.GetInt32(6)
        ));
    }

    var optimizedRoute = routePoints
        .OrderBy(r => r.Row)
        .ThenBy(r => r.Col)
        .ThenBy(r => r.Level)
        .Select(r => new {
            shelf_id = r.ShelfId,
            shelf_code = r.ShelfCode,
            row = r.Row,
            col = r.Col,
            level = r.Level,
            component_name = r.ComponentName,
            quantity = r.Quantity
        })
        .ToList();

    return Results.Json(optimizedRoute);
});

// Hiányzó alkatrészek
app.MapGet("/api/missing-components", async () => {
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var command = new MySqlCommand(
        @"SELECT c.name, c.component_id,
                 COALESCE(SUM(i.quantity), 0) as current_stock,
                 COALESCE(SUM(pc.quantity_needed), 0) as needed_total
          FROM Components c
          LEFT JOIN Inventory i ON c.component_id = i.component_id
          LEFT JOIN ProjectComponents pc ON c.component_id = pc.component_id AND pc.status IN ('pending', 'reserved')
          GROUP BY c.component_id, c.name
          HAVING COALESCE(SUM(i.quantity), 0) < COALESCE(SUM(pc.quantity_needed), 0)",
        connection
    );

    var missingComponents = new List<object>();
    using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync()) {
        var currentStock = reader.GetInt32(2);
        var neededTotal = reader.GetInt32(3);

        missingComponents.Add(new {
            component_id = reader.GetInt32(1),
            name = reader.GetString(0),
            current_stock = currentStock,
            needed_total = neededTotal,
            missing_quantity = neededTotal - currentStock
        });
    }

    return Results.Json(missingComponents);
});

// Foglalt alkatrészek kiadása
app.MapPost("/api/projects/{projectId}/release-components", async (int projectId) => {
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var releaseCommand = new MySqlCommand(
        @"UPDATE rc SET released_at = GETDATE()
          FROM ReservedComponents rc
          JOIN ProjectComponents pc ON rc.project_component_id = pc.project_component_id
          WHERE pc.project_id = @projectId AND rc.released_at IS NULL",
        connection
    );
    releaseCommand.Parameters.AddWithValue("@projectId", projectId);
    await releaseCommand.ExecuteNonQueryAsync();

    var updateCommand = new MySqlCommand(
        "UPDATE ProjectComponents SET status = 'released' WHERE project_id = @projectId",
        connection
    );
    updateCommand.Parameters.AddWithValue("@projectId", projectId);
    await updateCommand.ExecuteNonQueryAsync();

    return Results.Ok();
});

// Raktár statisztikák
app.MapGet("/api/warehouse/stats", async () => {
    using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    var stats = new Dictionary<string, object>();

    var totalComponentsCommand = new MySqlCommand("SELECT COUNT(*) FROM Components", connection);
    stats["total_components"] = await totalComponentsCommand.ExecuteScalarAsync() ?? 0;

    var inventoryCommand = new MySqlCommand("SELECT SUM(quantity) FROM Inventory", connection);
    var totalInventoryResult = await inventoryCommand.ExecuteScalarAsync();
    stats["total_inventory"] = totalInventoryResult == DBNull.Value ? 0 : totalInventoryResult;

    var emptyShelvesCommand = new MySqlCommand(
        "SELECT COUNT(*) FROM Shelves s WHERE NOT EXISTS (SELECT 1 FROM Inventory i WHERE i.shelf_id = s.shelf_id)",
        connection
    );
    stats["empty_shelves"] = await emptyShelvesCommand.ExecuteScalarAsync() ?? 0;

    var activeProjectsCommand = new MySqlCommand("SELECT COUNT(*) FROM Projects WHERE status = 'InProgress'", connection);
    stats["active_projects"] = await activeProjectsCommand.ExecuteScalarAsync() ?? 0;

    return Results.Json(stats);
});

app.Run();

record RoutePoint(int ShelfId, string ShelfCode, int Row, int Col, int Level, string ComponentName, int Quantity);