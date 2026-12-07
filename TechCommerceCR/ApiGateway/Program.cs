var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.AddHttpClient("OrdersApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:OrdersApi"]
        ?? throw new InvalidOperationException("Falta Services:OrdersApi"));
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<ApiGateway.Services.OrdersGatewayService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
