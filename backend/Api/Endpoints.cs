using System.Data;
using System.Globalization;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UrbanMart.Application;
using UrbanMart.Domain;
using UrbanMart.Infrastructure;

namespace UrbanMart.Api;

public static class Endpoints
{
    public static void MapUrbanMart(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/health", () => Results.Ok(new { status = "Healthy" })).WithTags("Health");
        api.MapGet("/ready", Ready).WithTags("Health")
            .Produces(StatusCodes.Status200OK).ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        api.MapGet("/categories", (StoreDb db, CancellationToken ct) => db.Categories.OrderBy(x => x.Name)
            .Select(x => new CategoryView(x.Name, x.Slug)).ToListAsync(ct)).WithTags("Products");
        api.MapGet("/products", Products).WithTags("Products").Produces<Page<ProductView>>();
        api.MapGet("/products/{id:int}", Product).WithTags("Products").Produces<ProductView>();

        var auth = api.MapGroup("/auth/otp").WithTags("Authentication").RequireRateLimiting("otp");
        auth.MapPost("/send", SendOtp);
        auth.MapPost("/verify", VerifyOtp).Produces<TokenView>();
        var customer = api.MapGroup("").RequireAuthorization("Customer");
        customer.MapGet("/cart", async (HttpContext ctx, StoreDb db, CancellationToken ct) =>
            await ReadCart(db, UserId(ctx), ct)).WithTags("Cart");
        customer.MapPost("/cart/items", SetCartItem).WithTags("Cart").Produces<CartView>();
        customer.MapDelete("/cart/items/{id:int}", RemoveCartItem).WithTags("Cart").Produces<CartView>();
        customer.MapPost("/payments/create-order", CreateOrder).WithTags("Payments").Produces<PaymentOrder>();
        customer.MapPost("/payments/verify", VerifyPayment).WithTags("Payments").Produces<OrderView>();
        customer.MapGet("/orders", OrderHistory).WithTags("Orders").Produces<OrderView[]>();
        customer.MapGet("/orders/{id:int}", async (int id, HttpContext ctx, CheckoutService checkout, CancellationToken ct) =>
            await checkout.LoadOrderAsync(UserId(ctx), id, ct) is { } order
                ? Results.Ok(order) : Results.NotFound()).WithTags("Orders").Produces<OrderView>();
    }

    private static async Task<IResult> Ready(StoreDb db, ILogger<StoreDb> log, CancellationToken ct)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync("SELECT 1", ct);
            return Results.Ok(new { status = "Ready", db = "Connected" });
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            log.LogWarning("Store readiness check failed: {FailureType}", ex.GetType().Name);
            return Results.Problem(statusCode: 503, title: "Database unavailable");
        }
    }

    private static async Task<Page<ProductView>> Products(StoreDb db, CancellationToken ct,
        string? search = null, string? category = null, string? sort = null, int page = 1, int pageSize = 12)
    {
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim()[..Math.Min(search.Trim().Length, 120)];
            query = query.Where(x => x.Name.Contains(term) || x.Description.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category.Slug == category);
        var total = await query.CountAsync(ct);
        query = sort switch
        {
            "price-asc" => query.OrderBy(x => x.Price).ThenBy(x => x.Id),
            "price-desc" => query.OrderByDescending(x => x.Price).ThenBy(x => x.Id),
            _ => query.OrderBy(x => x.Name).ThenBy(x => x.Id)
        };
        var items = await ProjectProducts(query.Skip((page - 1) * pageSize).Take(pageSize)).ToListAsync(ct);
        return new Page<ProductView>(items, page, pageSize, total);
    }

    private static IQueryable<ProductView> ProjectProducts(IQueryable<Product> query) => query
        .Select(x => new ProductView(x.Id, x.Name, x.Description, x.Price, x.Stock, x.ImageUrl, x.Category.Name));

    private static async Task<IResult> Product(int id, StoreDb db, CancellationToken ct) =>
        await ProjectProducts(db.Products.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync(ct) is { } product
            ? Results.Ok(product) : Results.NotFound();

    private static async Task<IResult> SendOtp(EmailRequest request, IValidator<EmailRequest> validator,
        OtpService otp, CancellationToken ct)
    {
        var invalid = await Validate(request, validator, ct);
        if (invalid is not null) return invalid;
        return await otp.SendAsync(request.Email, ct)
            ? Results.Accepted(value: new { message = "Verification code sent", resendAfterSeconds = 30 })
            : Results.Problem(statusCode: 429, title: "Please wait before requesting another code");
    }

    private static async Task<IResult> VerifyOtp(VerifyOtpRequest request, IValidator<VerifyOtpRequest> validator,
        OtpService otp, TokenService tokens, TimeProvider time, CancellationToken ct)
    {
        var invalid = await Validate(request, validator, ct);
        if (invalid is not null) return invalid;
        var user = await otp.VerifyAsync(request, ct);
        return user is null ? Results.Problem(statusCode: 400, title: "Invalid or expired verification code")
            : Results.Ok(new TokenView(tokens.Issue(user, time.GetUtcNow()), user.Email));
    }

    private static async Task<CartView> ReadCart(StoreDb db, int userId, CancellationToken ct)
    {
        var lines = await db.Carts.Where(x => x.UserId == userId).SelectMany(x => x.Items)
            .OrderBy(x => x.Product.Name).Select(x => new CartLine(x.ProductId, x.Product.Name, x.Qty,
                x.Product.Price, x.Product.Stock)).ToListAsync(ct);
        return new CartView(lines, lines.Sum(x => x.Quantity * x.Price));
    }

    private static async Task<IResult> SetCartItem(CartItemRequest request, IValidator<CartItemRequest> validator,
        HttpContext ctx, StoreDb db, CancellationToken ct)
    {
        var invalid = await Validate(request, validator, ct);
        if (invalid is not null) return invalid;
        var userId = UserId(ctx);
        if (request.Quantity == 0) return await RemoveCartItem(request.ProductId, ctx, db, ct);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var stock = await db.Products.Where(x => x.Id == request.ProductId).Select(x => (int?)x.Stock).SingleOrDefaultAsync(ct);
        if (stock is null) return Results.NotFound();
        if (request.Quantity > stock) return Results.Problem(statusCode: 409, title: "Requested quantity exceeds stock");
        var cart = await db.Carts.Include(x => x.Items).SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            db.Carts.Add(cart);
        }
        var line = cart.Items.SingleOrDefault(x => x.ProductId == request.ProductId);
        if (line is null) cart.Items.Add(new CartItem { ProductId = request.ProductId, Qty = request.Quantity });
        else line.Qty = request.Quantity;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Results.Ok(await ReadCart(db, userId, ct));
    }

    private static async Task<IResult> RemoveCartItem(int id, HttpContext ctx, StoreDb db, CancellationToken ct)
    {
        var userId = UserId(ctx);
        var cartId = db.Carts.Where(x => x.UserId == userId).Select(x => x.Id);
        await db.CartItems.Where(x => x.ProductId == id && cartId.Contains(x.CartId)).ExecuteDeleteAsync(ct);
        return Results.Ok(await ReadCart(db, userId, ct));
    }

    private static async Task<IResult> CreateOrder(AddressRequest request, IValidator<AddressRequest> validator,
        CheckoutService checkout, HttpContext ctx, CancellationToken ct)
    {
        var invalid = await Validate(request, validator, ct);
        if (invalid is not null) return invalid;
        var order = await checkout.CreateAsync(UserId(ctx), request, ct);
        return order is null ? Results.Problem(statusCode: 409, title: "Cart is empty or an item is out of stock")
            : Results.Ok(order);
    }

    private static async Task<IResult> VerifyPayment(VerifyPaymentRequest request, IValidator<VerifyPaymentRequest> validator,
        CheckoutService checkout, HttpContext ctx, CancellationToken ct)
    {
        var invalid = await Validate(request, validator, ct);
        if (invalid is not null) return invalid;
        var order = await checkout.VerifyAsync(UserId(ctx), request, ct);
        return order is null ? Results.Problem(statusCode: 400, title: "Payment could not be verified") : Results.Ok(order);
    }

    private static async Task<OrderView[]> OrderHistory(HttpContext ctx, StoreDb db, CancellationToken ct)
    {
        var userId = UserId(ctx);
        var orders = await db.Orders.AsNoTracking().Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt).Include(x => x.Items).Take(100).ToListAsync(ct);
        return orders.Select(CheckoutService.ToView).ToArray();
    }

    private static async Task<IResult?> Validate<T>(T request, IValidator<T> validator, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(request, ct);
        return result.IsValid ? null : Results.ValidationProblem(result.ToDictionary());
    }

    private static int UserId(HttpContext context) =>
        int.Parse(context.User.FindFirst("sub")!.Value, CultureInfo.InvariantCulture);
}
