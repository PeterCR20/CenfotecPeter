using NotificationsConsumer;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHttpClient("EmailApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["EmailApi:BaseUrl"]
        ?? throw new InvalidOperationException("Falta EmailApi:BaseUrl"));
    client.Timeout = TimeSpan.FromSeconds(
        builder.Configuration.GetValue("EmailApi:TimeoutSeconds", 15));
});
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
