using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Apazone.Api.Controllers;
using Apazone.Api.Admin;
using Apazone.Application.Admin;
using Apazone.Infrastructure.Admin;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

var count=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);count++;}
var database="Apazone_Test_Admin_"+Guid.NewGuid().ToString("N");
var cs=new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("APAZONE_TEST_SQL")??"Server=localhost;Integrated Security=true;Encrypt=true;TrustServerCertificate=true"){InitialCatalog=database};
Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection",cs.ConnectionString);
var root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../"));
await using var factory=new WebApplicationFactory<AdminAuthController>().WithWebHostBuilder(b=>b.UseEnvironment("Development").UseSetting("AdminSecurity:DevelopmentPasswordOnly","false").UseContentRoot(Path.Combine(root,"API/Apazone")).ConfigureLogging(l=>{}));
const string password="Test-Only_94!Password";
var authenticatorCodes=new Dictionary<string,string>();
Guid rootId=Guid.Empty,secondId=Guid.Empty,managerId=Guid.Empty,moderatorId=Guid.Empty,auditorId=Guid.Empty,ordinaryId=Guid.Empty;
try
{
 await using(var scope=factory.Services.CreateAsyncScope())
 {
  var db=scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();await db.Database.MigrateAsync();
  var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
  foreach(var role in AdminPermissions.RoleNames)Check((await roles.CreateAsync(new IdentityRole<Guid>{Id=Guid.NewGuid(),Name=role})).Succeeded,"Seed role "+role);
  var users=scope.ServiceProvider.GetRequiredService<UserManager<ApazoneUser>>();
  async Task<Guid> Seed(string name,string? role){var u=new ApazoneUser{Id=Guid.NewGuid(),UserName=name,Email=name+"@example.test",EmailConfirmed=true};var result=await users.CreateAsync(u,password);if(!result.Succeeded)throw new Exception(string.Join(",",result.Errors.Select(x=>x.Code)));if(role!=null)await users.AddToRoleAsync(u,role);return u.Id;}
  rootId=await Seed("testroot","Admin");secondId=await Seed("secondroot","Admin");managerId=await Seed("usermanager","UserAdmin");moderatorId=await Seed("moderator","Moderator");auditorId=await Seed("auditor","Auditor");ordinaryId=await Seed("ordinary",null);
  var legacy=await db.Users.SingleAsync(x=>x.Id==rootId);legacy.Email=null;legacy.NormalizedEmail=null;await db.SaveChangesAsync();
 }
 HttpClient Client()=>factory.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false,HandleCookies=true});
 async Task<JsonObject> Json(HttpResponseMessage r){var text=await r.Content.ReadAsStringAsync();return string.IsNullOrEmpty(text)?new JsonObject():JsonNode.Parse(text)?.AsObject()??new JsonObject();}
 async Task<HttpResponseMessage> Write(HttpClient c,string path,object body,string method="POST",string? version=null,string? key=null,bool csrf=true)
 {
  var request=new HttpRequestMessage(new HttpMethod(method),"/api/v1/admin"+path){Content=JsonContent.Create(body)};
  if(csrf){var session=await c.GetFromJsonAsync<JsonObject>("/api/v1/admin/auth/session");request.Headers.Add("X-CSRF-TOKEN",session!["csrfToken"]!.GetValue<string>());}
  if(version!=null)request.Headers.TryAddWithoutValidation("If-Match","\""+version+"\"");if(key!=null)request.Headers.Add("Idempotency-Key",key);
  return await c.SendAsync(request);
 }
 async Task<string[]> Enroll(HttpClient c,string name)
 {
  var response=await Write(c,"/auth/login",new{username=name,password});Check((await Json(response))["status"]?.GetValue<string>()=="enrollment_required","Password grants enrollment only: "+name);
  Check((await c.GetAsync("/api/v1/admin/dashboard")).StatusCode==HttpStatusCode.Unauthorized,"Enrollment cannot access admin data: "+name);
  if(name=="testroot")Check((int)(await Write(c,"/auth/mfa/setup",new{})).StatusCode==422,"Username-only administrator must supply email before MFA setup");
  var setup=await Json(await Write(c,"/auth/mfa/setup",new{email=name+"@example.test"}));var key=setup["key"]!.GetValue<string>();authenticatorCodes[name]=Totp(key);
  var confirm=await Write(c,"/auth/mfa/confirm",new{code=authenticatorCodes[name]});Check(confirm.StatusCode==HttpStatusCode.OK,"MFA enrollment succeeds: "+name);
  var codes=(await Json(confirm))["codes"]!.AsArray().Select(x=>x!.GetValue<string>()).ToArray();Check(codes.Length==10&&codes.Distinct().Count()==10,"Unique recovery codes: "+name);return codes;
 }
 using var anon=Client();Check((await anon.GetAsync("/api/v1/admin/users")).StatusCode==HttpStatusCode.Unauthorized,"Anonymous administrator access rejected");
 Check((await Write(anon,"/auth/login",new{username="testroot",password},csrf:false)).StatusCode==HttpStatusCode.BadRequest,"Login requires CSRF");
 Check((await Write(anon,"/auth/login",new{username="ordinary",password})).StatusCode==HttpStatusCode.Unauthorized,"Ordinary account cannot enroll as admin");
 // The ordinary Identity cookie, even with an Admin role, cannot authorize the separate portal.
 var standardSession=await anon.GetFromJsonAsync<JsonObject>("/api/v1/auth/session");var standard=new HttpRequestMessage(HttpMethod.Post,"/api/v1/auth/login"){Content=JsonContent.Create(new{email="testroot",password})};standard.Headers.Add("X-CSRF-TOKEN",standardSession!["csrfToken"]!.GetValue<string>());Check((await anon.SendAsync(standard)).IsSuccessStatusCode,"Standard developer login is available");Check((await anon.GetAsync("/api/v1/admin/dashboard")).StatusCode==HttpStatusCode.Unauthorized,"Developer admin role cookie cannot bypass separate MFA");
 using var admin=Client();var rootCodes=await Enroll(admin,"testroot");
 Check((await Write(admin,"/auth/reauth",new{password,code=authenticatorCodes["testroot"]})).StatusCode==HttpStatusCode.Unauthorized,"Consumed authenticator code cannot be replayed");
 Check((await Write(admin,"/auth/reauth",new{password,recoveryCode=rootCodes[0]})).IsSuccessStatusCode,"Unused recovery code can reauthenticate");
 Check((await Write(admin,"/auth/reauth",new{password,recoveryCode=rootCodes[0]})).StatusCode==HttpStatusCode.Unauthorized,"Recovery code can only be used once");
 Check((await admin.GetAsync("/api/v1/admin/dashboard")).IsSuccessStatusCode,"Admin can read actual dashboard");
 await using(var scope=factory.Services.CreateAsyncScope())
 {
  var db=scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();var stored=await db.UserTokens.Where(x=>x.UserId==rootId&&x.Name=="AuthenticatorKey").Select(x=>x.Value).SingleAsync();Check(stored?.StartsWith("dp:")==true,"Authenticator key is encrypted at rest");Check(!await db.AdminRecoveryCodes.AnyAsync(x=>rootCodes.Contains(x.Hash)),"Recovery secrets are not stored as plaintext");
 }
 await DistributionChecks.Run(factory.Services,admin,anon,root,rootId,Check);
 // Cookies are opaque/protected; deliberately age only a synthetic test cookie to exercise server freshness.
 using var stale=Client();await using(var scope=factory.Services.CreateAsyncScope())
 {
  var services=scope.ServiceProvider;var users=services.GetRequiredService<UserManager<ApazoneUser>>();var u=(await users.FindByIdAsync(rootId.ToString()))!;var principal=await services.GetRequiredService<IUserClaimsPrincipalFactory<ApazoneUser>>().CreateAsync(u);var identity=(System.Security.Claims.ClaimsIdentity)principal.Identity!;identity.AddClaim(new("amr","mfa"));identity.AddClaim(new("admin_stamp",u.SecurityStamp!));identity.AddClaim(new("admin_auth_at",DateTimeOffset.UtcNow.AddMinutes(-6).ToUnixTimeSeconds().ToString()));var options=services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(AdminSchemes.Cookie);var value=options.TicketDataFormat.Protect(new AuthenticationTicket(principal,new AuthenticationProperties{ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(10)},AdminSchemes.Cookie));stale.DefaultRequestHeaders.Add("Cookie","apazone.admin="+value);
 }
 var create=new{username="createduser",email="created@example.test",password,reason="Security integration test"};
 Check((int)(await Write(stale,"/users",create,key:Guid.NewGuid().ToString())).StatusCode==428,"Old MFA cannot perform sensitive writes");
 var operation=Guid.NewGuid().ToString();var createdResponse=await Write(admin,"/users",create,key:operation);var created=await Json(createdResponse);Check(createdResponse.StatusCode==HttpStatusCode.Created,"Admin creates ordinary user");var target=created["id"]!.GetValue<string>();var version=created["version"]!.GetValue<string>();Check(created["roles"]!.AsArray().Count==0&&!created["emailConfirmed"]!.GetValue<bool>(),"Created users receive no privileges or email verification");
 var replay=await Json(await Write(admin,"/users",create,key:operation));Check(replay["id"]!.GetValue<string>()==target,"Same idempotency key returns original result");Check((int)(await Write(admin,"/users",new{username="different",email="different@example.test",password,reason="Security integration test"},key:operation)).StatusCode==409,"Conflicting idempotent request rejected");
 Check((int)(await Write(admin,$"/users/{target}/status",new{disabled=true,reason="Integration suspension"},method:"PATCH",key:Guid.NewGuid().ToString())).StatusCode==428,"If-Match required for user changes");
 var disable=await Write(admin,$"/users/{target}/status",new{disabled=true,reason="Integration suspension"},"PATCH",version,Guid.NewGuid().ToString());Check(disable.IsSuccessStatusCode,"Disable account succeeds");var disabled=await Json(disable);
 Check((int)(await Write(admin,$"/users/{target}/status",new{disabled=false,reason="Integration reactivation"},"PATCH",version,Guid.NewGuid().ToString())).StatusCode==409,"Stale concurrency stamp rejected");
 Check((await Write(admin,$"/users/{target}/status",new{disabled=false,reason="Integration reactivation"},"PATCH",disabled["version"]!.GetValue<string>(),Guid.NewGuid().ToString())).IsSuccessStatusCode,"Reactivation uses latest concurrency stamp");
 var self=(await admin.GetFromJsonAsync<JsonObject>($"/api/v1/admin/users/{rootId}"))!["user"]!;Check((int)(await Write(admin,$"/users/{rootId}/roles",new{roles=Array.Empty<string>(),reason="Test self demotion blocked"},"PUT",self["version"]!.GetValue<string>(),Guid.NewGuid().ToString())).StatusCode==409,"Self role change blocked");
 // Direct SQL immutability, atomic audit and no sensitive material in the audit payload.
 await using(var scope=factory.Services.CreateAsyncScope())
 {
  var db=scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();Check(await db.AdminAudit.CountAsync(x=>x.Action=="user.created")==1,"Idempotent replay emits exactly one audit record");Check(!await db.AdminAudit.AnyAsync(x=>x.Changes.Contains(password)||x.Reason.Contains(password)),"Passwords excluded from administrator audit");
  foreach(var sql in new[]{"UPDATE AdminAudit SET Reason='tampered'","DELETE FROM AdminAudit"}){try{await db.Database.ExecuteSqlRawAsync(sql);throw new Exception("Audit mutation unexpectedly permitted");}catch(SqlException e)when(e.Number==51002){Check(true,"SQL blocks audit "+sql.Split(' ')[0]);}}
 }
 // Exhausted login limits are expected to reject excess attempts, while each host gets its own bucket.
 using var limited=Client();HttpResponseMessage? last=null;for(var i=0;i<12;i++)last=await Write(limited,"/auth/login",new{username="unknown",password});Check((int)last!.StatusCode==429&&last.Headers.RetryAfter!=null,"Authentication rate limit sends Retry-After");
 // Other roles are tested against the same persistence through the CQRS authorization pipeline.
 await AdminPolicyChecks.Run(factory.Services,rootId,managerId,moderatorId,auditorId,ordinaryId,secondId,Check);
 Check((await admin.GetAsync("/api/v1/admin/dashboard")).StatusCode==HttpStatusCode.Unauthorized,"Security stamp invalidates an existing administrator cookie immediately");
 await using(var development=new WebApplicationFactory<AdminAuthController>().WithWebHostBuilder(b=>b.UseEnvironment("Development").UseSetting("AdminSecurity:DevelopmentPasswordOnly","true").UseContentRoot(Path.Combine(root,"API/Apazone"))))
 {
  using var client=development.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
  var response=await Write(client,"/auth/login",new{username="secondroot",password});Check((await Json(response))["status"]?.GetValue<string>()=="authenticated","Explicit development override allows password-only admin login");
  Check((await client.GetAsync("/api/v1/admin/dashboard")).IsSuccessStatusCode,"Development password-only cookie can access admin portal");
  var session=await client.GetFromJsonAsync<JsonObject>("/api/v1/admin/auth/session");Check(session!["authenticated"]!.GetValue<bool>()&&session["permissions"]!.AsArray().Count>0,"Development override retains role permissions");
  Check((await Write(client,"/auth/reauth",new{password})).IsSuccessStatusCode,"Development reauthentication accepts password without factor");
  var cookie=response.Headers.GetValues("Set-Cookie").First(x=>x.StartsWith("apazone.admin="));var value=cookie.Split(';')[0]["apazone.admin=".Length..];var options=development.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(AdminSchemes.Cookie);var principal=options.TicketDataFormat.Unprotect(value)!.Principal;Check(principal.HasClaim("amr","pwd")&&!principal.HasClaim("amr","mfa"),"Password-only session is never labeled MFA");
 }
 await using(var production=new WebApplicationFactory<AdminAuthController>().WithWebHostBuilder(b=>b.UseEnvironment("Production").UseSetting("AdminSecurity:DevelopmentPasswordOnly","true").UseSetting("Distribution:StorageRoot",Path.Combine(root,"API/Apazone")).UseContentRoot(Path.Combine(root,"API/Apazone")).UseSetting("DataProtection:KeyPath",Path.Combine(root,".local/admin-test-keys"))))
 {
  using var client=production.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
  await using(var scope=production.Services.CreateAsyncScope())
  {
   var db=scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();var demoId=await db.Apps.Where(a=>a.Identity=="ir.apazone.test.download").Select(a=>a.Id).SingleAsync();Check((await client.GetAsync($"/api/v1/catalog/{demoId}")).StatusCode==HttpStatusCode.NotFound&&(await client.GetAsync($"/api/v1/catalog/{demoId}/download")).StatusCode==HttpStatusCode.NotFound,"Production hides demo pages and download targets");var catalog=await client.GetFromJsonAsync<JsonObject>("/api/v1/catalog?pageSize=100");Check(!catalog!["items"]!.AsArray().Any(a=>a!["isDemo"]!.GetValue<bool>()),"Production catalog excludes all demo listings");
   try{scope.ServiceProvider.GetRequiredService<Apazone.Application.Distribution.IArtifactStorage>().PathFor(Guid.NewGuid().ToString("N"));throw new Exception("Production accepted content-root file storage");}catch(Apazone.Application.Abstractions.AppException e)when(e.Status==503&&e.Code=="unsafe_storage"){Check(true,"Production rejects file storage equal to its public application root");}
   try{await using var image=File.OpenRead(Path.Combine(root,"assets/demo/apazone-demo.png"));await scope.ServiceProvider.GetRequiredService<Apazone.Application.Distribution.IArtifactStorage>().Upload(image,"demo.png",true,rootId,default);throw new Exception("Production accepted demo upload");}catch(Apazone.Application.Abstractions.AppException e)when(e.Status==422){Check(true,"Production rejects demo uploads even for an operator");}
  }
  Check((await client.GetAsync("/swagger/v1/swagger.json")).StatusCode==HttpStatusCode.NotFound,"Production hides Swagger");
  Check((await client.GetAsync("/api/v1/health/ready")).IsSuccessStatusCode,"Production readiness validates SQL and migrations");
  var csrfResponse=await client.GetAsync("/api/v1/admin/auth/session");var csrfCookie=string.Join(";",csrfResponse.Headers.GetValues("Set-Cookie"));Check(csrfCookie.Contains("apazone.csrf=")&&csrfCookie.Contains("secure",StringComparison.OrdinalIgnoreCase)&&csrfCookie.Contains("httponly",StringComparison.OrdinalIgnoreCase),"Production antiforgery cookie is Secure and HttpOnly");
  var enrollment=await Write(client,"/auth/login",new{username="secondroot",password});Check(enrollment.IsSuccessStatusCode,"Production permits confirmed staff to begin MFA enrollment");Check((await Json(enrollment))["status"]?.GetValue<string>()=="enrollment_required","Production ignores password-only override and still requires MFA");
  var cookie=string.Join(";",enrollment.Headers.GetValues("Set-Cookie"));Check(cookie.Contains("secure",StringComparison.OrdinalIgnoreCase)&&cookie.Contains("httponly",StringComparison.OrdinalIgnoreCase)&&cookie.Contains("samesite=strict",StringComparison.OrdinalIgnoreCase),"Production admin cookies enforce Secure, HttpOnly, SameSite Strict");
  Check(!cookie.Contains("apazone.session="),"Admin login never creates a developer session");
 }
 Console.WriteLine($"RESULT: {count} administrator security checks passed on isolated SQL Server database");
}
finally
{
 if(!database.StartsWith("Apazone_Test_Admin_",StringComparison.Ordinal))throw new InvalidOperationException("Unsafe cleanup target");
 await using var scope=factory.Services.CreateAsyncScope();await scope.ServiceProvider.GetRequiredService<ApazoneDbContext>().Database.EnsureDeletedAsync();Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection",null);
}
static string Totp(string secret)
{
 const string alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";var bytes=new List<byte>();var bits=0;var buffer=0;foreach(var c in secret.ToUpperInvariant().TrimEnd('=')){buffer=(buffer<<5)|alphabet.IndexOf(c);bits+=5;if(bits>=8){bits-=8;bytes.Add((byte)(buffer>>bits));}}
 var counter=BitConverter.GetBytes(IPAddress.HostToNetworkOrder(DateTimeOffset.UtcNow.ToUnixTimeSeconds()/30));var hash=HMACSHA1.HashData(bytes.ToArray(),counter);var offset=hash[^1]&15;var binary=((hash[offset]&127)<<24)|(hash[offset+1]<<16)|(hash[offset+2]<<8)|hash[offset+3];return(binary%1000000).ToString("D6");
}