using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Apazone.Application.Admin;
using Apazone.Application.Distribution;
using Apazone.Domain.Apps;
using Apazone.Infrastructure.Admin;
using Apazone.Infrastructure.Distribution;
using Apazone.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
internal static class DemoSeeder
{
 public static async Task Run()
 {
  if(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")!="Development"||Environment.GetEnvironmentVariable("APAZONE_DEMO_SEED")!="YES")throw new InvalidOperationException("Demo seeding requires explicit Development environment and APAZONE_DEMO_SEED=YES");
  var root=Directory.GetCurrentDirectory();var api=Path.Combine(root,"API/Apazone");if(!File.Exists(Path.Combine(api,"Apazone.csproj")))throw new InvalidOperationException("Run this utility from the repository root");
  var config=new ConfigurationBuilder().SetBasePath(api).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json").AddEnvironmentVariables().Build();var connection=config.GetConnectionString("DefaultConnection")??throw new InvalidOperationException("Development SQL connection required");if(new SqlConnectionStringBuilder(connection).InitialCatalog!="Apazone_Development")throw new InvalidOperationException("Demo seed is restricted to Apazone_Development");
  var services=new ServiceCollection();services.AddLogging();services.AddSingleton<IConfiguration>(config);services.AddSingleton<IHostEnvironment>(new DemoEnvironment(api));services.AddDbContext<ApazoneDbContext>(o=>o.UseSqlServer(connection));services.AddScoped<IAdminAccess,AdminAccess>();services.AddScoped<IArtifactStorage,ArtifactStorage>();services.AddScoped<IDistributionRepository,DistributionRepository>();
  services.AddScoped<IAdminSession>(sp=>{var db=sp.GetRequiredService<ApazoneDbContext>();var actor=db.Users.Single(u=>u.NormalizedUserName=="APAZONEADMIN"&&!u.IsDisabled);return new SeedSession(actor.Id,actor.SecurityStamp!);});
  await using var provider=services.BuildServiceProvider();Guid artifactId;
  await using(var scope=provider.CreateAsyncScope())
  {var db=scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();if((await db.Database.GetPendingMigrationsAsync()).Any())throw new InvalidOperationException("Apply migrations before seeding");var asset=Path.Combine(root,"assets/demo/apazone-demo.png");var hash=Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(asset))).ToLowerInvariant();var storage=scope.ServiceProvider.GetRequiredService<IArtifactStorage>();var existing=await db.StoreArtifacts.FirstOrDefaultAsync(a=>a.IsDemo&&a.Sha256==hash);if(existing!=null&&File.Exists(storage.PathFor(existing.StorageKey)))artifactId=existing.Id;else{await using var file=File.OpenRead(asset);artifactId=(await storage.Upload(file,"apazone-demo.png",true,scope.ServiceProvider.GetRequiredService<IAdminSession>().UserId,default)).Id;}}
  var labels=new[]{"یادداشت","تقویم","ماشین‌حساب","آب‌وهوا","مدیریت فایل","پخش موسیقی","گالری","دوربین","نقشه","مترجم","یادآور","مدیریت کارها","مطالعه کتاب","پادکست","رادیو","ویرایش عکس","طراحی","تمرین زبان","آشپزی","سلامت","ورزش","سفر","خبرخوان","آموزش","ابزار شبکه","اسکن سند","ضبط صدا","مدیریت هزینه","پشتیبان‌گیری","شخصی‌سازی"};var items=new List<object>();
  for(var i=0;i<labels.Length;i++)
  {await using var scope=provider.CreateAsyncScope();var identity=$"ir.apazone.demo.sample{i+1:00}";var title=$"نمونهٔ تستی {i+1:00} · {labels[i]}";var key=new Guid(SHA256.HashData(Encoding.UTF8.GetBytes("Apazone.DemoCatalog.v1:"+identity)).AsSpan(0,16)).ToString();var input=new ExternalAppInput(AppPlatform.Android,identity,title,"نمونهٔ آزمایشی دانلود؛ فایل PNG است و برنامه قابل نصب نیست.",$"این مورد نمونهٔ تستی «{labels[i]}» است. فایل دانلودی فقط تصویر تولیدشده برای آزمایش دریافت فایل در آپازون است؛ نرم‌افزار واقعی یا APK نیست.",i<10?"ابزار":i<20?"سبک زندگی":"آموزش و کاربردی","demo-1.0","","نمونه‌های آزمایشی آپازون","","تیم آپازون (نمونهٔ ساختگی)","Apazone-Demo","",0,"ایجاد دادهٔ نمونه و تصویر دانلودی طبق درخواست مالک پروژه",artifactId);var result=await scope.ServiceProvider.GetRequiredService<IDistributionRepository>().Publish(null,input,null,key,default);items.Add(new{result.App.Id,result.App.Title,result.App.Identity,Page=$"http://127.0.0.1:3100/apps/{result.App.Id}",Download=$"http://127.0.0.1:3100/api/v1/catalog/{result.App.Id}/download"});}
  Directory.CreateDirectory(Path.Combine(root,".local"));await File.WriteAllTextAsync(Path.Combine(root,".local/demo-catalog.json"),JsonSerializer.Serialize(items,new JsonSerializerOptions{WriteIndented=true}));Console.WriteLine("Published 30 clearly labeled demo listings. All downloads are the same sample PNG, not installers. Re-running uses stable idempotency keys.");
 }
 private sealed record SeedSession(Guid UserId,string SecurityStamp):IAdminSession{public bool Mfa=>false;public bool DevelopmentPasswordOnly=>true;public DateTime AuthenticatedAt=>DateTime.UtcNow;public string TraceId=>"offline-owner-demo-seed";}
 private sealed class DemoEnvironment(string root):IHostEnvironment{public string EnvironmentName{get;set;}=Environments.Development;public string ApplicationName{get;set;}="Apazone";public string ContentRootPath{get;set;}=root;public IFileProvider ContentRootFileProvider{get;set;}=new PhysicalFileProvider(root);}
}