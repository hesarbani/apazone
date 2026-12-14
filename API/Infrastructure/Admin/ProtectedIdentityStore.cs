using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
namespace Apazone.Infrastructure.Admin;
public sealed class ProtectedIdentityStore(ApazoneDbContext db,IDataProtectionProvider protection) : UserStore<ApazoneUser,IdentityRole<Guid>,ApazoneDbContext,Guid>(db)
{
 private readonly IDataProtector protector=protection.CreateProtector("Apazone.Authenticator.v1");
 public override Task SetAuthenticatorKeyAsync(ApazoneUser user,string key,CancellationToken ct=default)=>base.SetAuthenticatorKeyAsync(user,"dp:"+protector.Protect(key),ct);
 public override async Task<string?> GetAuthenticatorKeyAsync(ApazoneUser user,CancellationToken ct=default)
 {
    var value=await base.GetAuthenticatorKeyAsync(user,ct);
    if(value is null)return null;
    if(!value.StartsWith("dp:",StringComparison.Ordinal))throw new InvalidOperationException("Authenticator key must be encrypted before use.");
    return protector.Unprotect(value[3..]);
 }
}