var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options => options.AddPolicy("Lab", policy =>
    policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors("Lab");
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new
{
    service = "CheckoutClient",
    status = "ok",
    lab = "Bài thực hành số 6 - Quy trình mua hàng & Thống kê bán hàng",
    ui = "/",
    timeUtc = DateTime.UtcNow
}));

app.Run();
