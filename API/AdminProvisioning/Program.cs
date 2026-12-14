using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Apazone.Domain.Operations;
using Apazone.Infrastructure.Admin;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Offline operator utility. Never deploy this executable inside the API or Node content root.
if(args.SequenceEqual(new[]{"--seed-demo"})){await DemoSeeder.Run();return;}
string Required(string name)=>Environment.GetEnvironmentVariable(name) is {Length:>0} value?value:throw new InvalidOperationException("Missing required environment variable: "+name);
var command=Required("APAZONE_ADMIN_COMMAND");if(command is not "create" and not "reset-mfa")throw new InvalidOperationException("Command must be create or reset-mfa");
var username=Required("APAZONE_ADMIN_USERNAME");var reason=Required("APAZONE_ADMIN_REASON");if(reason.Length is <5 or >1000)throw new InvalidOperationException("Provide an auditable reason (5..1000 characters)");
var connection=Required("ConnectionStrings__DefaultConnection");var keyPath=Required("DataProtection__KeyPath");if(!Path.IsPathFullyQualified(keyPath)||!OperatingSystem.IsWindows())throw new InvalidOperationException("Absolute private key directory and Windows DPAPI required");
var services=new ServiceCollection();services.AddLogging();services.AddDbContext<ApazoneDbContext>(o=>o.UseSqlServer(connection));services.AddDataProtection().SetApplicationName("Apazone").PersistKeysToFileSystem(new DirectoryInfo(keyPath)).ProtectKeysWithDpapi();services.AddIdentityCore<ApazoneUser>(o=>{o.Password.RequiredLength=12;o.User.RequireUniqueEmail=true;}).AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<ApazoneDbContext>().AddDefaultTokenProviders();services.AddScoped<IUserStore<ApazoneUser>,ProtectedIdentityStore>();
await using var provider=services.BuildServiceProvider();await using var scope=provider.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();if((await db.Database.GetPendingMigrationsAsync()).Any())throw new InvalidOperationException("Apply reviewed migrations before provisioning");var users=scope.ServiceProvider.GetRequiredService<UserManager<ApazoneUser>>();var roleManager=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
await using var transaction=await db.Database.BeginTransactionAsync();var user=await users.FindByNameAsync(username);
void Succeeded(IdentityResult result){if(!result.Succeeded)throw new InvalidOperationException("Identity rejected operation: "+string.Join(",",result.Errors.Select(x=>x.Code)));}
if(command=="create")
{
 if(user!=null)throw new InvalidOperationException("User already exists; no password or roles changed");
 var email=Required("APAZONE_ADMIN_EMAIL");if(!new EmailAddressAttribute().IsValid(email)||Required("APAZONE_ADMIN_EMAIL_VERIFIED")!="true")throw new InvalidOperationException("Verify email ownership out of band before setting APAZONE_ADMIN_EMAIL_VERIFIED=true");
 var password=Required("APAZONE_ADMIN_PASSWORD");try{user=new ApazoneUser{Id=Guid.NewGuid(),UserName=username,Email=email,EmailConfirmed=true};Succeeded(await users.CreateAsync(user,password));}finally{Environment.SetEnvironmentVariable("APAZONE_ADMIN_PASSWORD",null);}
 if(!await roleManager.RoleExistsAsync("Admin"))Succeeded(await roleManager.CreateAsync(new IdentityRole<Guid>{Id=Guid.NewGuid(),Name="Admin"}));Succeeded(await users.AddToRoleAsync(user,"Admin"));
}
else
{
 if(user==null||!await users.IsInRoleAsync(user,"Admin"))throw new InvalidOperationException("A root administrator target is required");
 if(Required("APAZONE_ADMIN_RESET_APPROVAL")!="RESET-MFA:"+username)throw new InvalidOperationException("Explicit reset approval does not match target");
 Succeeded(await users.SetTwoFactorEnabledAsync(user,false));Succeeded(await users.ResetAuthenticatorKeyAsync(user));Succeeded(await users.UpdateSecurityStampAsync(user));await db.AdminRecoveryCodes.Where(x=>x.UserId==user.Id).ExecuteDeleteAsync();await db.AdminMfaUses.Where(x=>x.UserId==user.Id).ExecuteDeleteAsync();
}
db.AdminAudit.Add(new AdminAuditRecord{ActorId=Guid.Empty,TargetId=user!.Id,Action="operator."+command,Reason=reason,Changes=JsonSerializer.Serialize(new{Operator=Environment.UserDomainName+"\\"+Environment.UserName,Target=username,EmailVerified=user.EmailConfirmed}),TraceId="offline-"+Guid.NewGuid().ToString("N")});await db.SaveChangesAsync();await transaction.CommitAsync();Console.WriteLine("Administrator operation completed and audited. Next login requires MFA enrollment.");