using BasicPaymentWorkflow.Models;
using BasicPaymentWorkflow.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<CloverSettings>(
    builder.Configuration.GetSection("Clover"));

builder.Services.AddHttpClient<CloverAuthService>();
builder.Services.AddHttpClient<CloverPaymentService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();

app.Run("http://localhost:5000");
