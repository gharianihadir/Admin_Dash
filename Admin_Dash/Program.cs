using Admin_Dash.Hubs;
using Admin_Dash.Services;
using Microsoft.AspNetCore.SignalR;
using static Admin_Dash.Services.MetadataService;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddSession();
builder.Services.AddSignalR();
builder.Services.AddHostedService<DashboardBackgroundService>();
builder.Services.AddSingleton<ConnectionStore>();
builder.Services.AddScoped<Admin_Dash.Services.MetadataService>();
builder.Services.AddHostedService<DashboardBackgroundService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSession();
app.UseRouting();

app.UseAuthorization();

/*app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");*/
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Setup}/{action=Connect}/{id?}");

app.MapHub<DashboardHub>("/hub");
app.Run();
