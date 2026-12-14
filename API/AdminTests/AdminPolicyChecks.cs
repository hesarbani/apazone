using Apazone.Application.Abstractions;
using Apazone.Application.Admin;
using Apazone.Infrastructure.Admin;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
internal static class AdminPolicyChecks
{
 public static async Task Run(IServiceProvider provider,Guid root,Guid manager,Guid moderator,Guid auditor,Guid ordinary,Guid second,Action<bool,string> check)
 {
  async Task With(Guid actor,Func<AdminRepository,AdminAccess,ApazoneDbContext,Task> run)
  {
   await using var scope=provider.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();var stamp=await db.Users.Where(x=>x.Id==actor).Select(x=>x.SecurityStamp).SingleAsync();var session=new TestSession(actor,stamp!);var access=new AdminAccess(db,session);var repo=new AdminRepository(db,scope.ServiceProvider.GetRequiredService<UserManager<ApazoneUser>>(),session,access);await run(repo,access,db);
  }
  async Task Denied(Func<Task> run,string name,int status=403){try{await run();throw new Exception("Unexpected permission: "+name);}catch(AppException e)when(e.Status==status){check(true,name);}}
  await With(manager,async(repo,access,db)=>{
   var list=await new AdminAuthorization<AdminUsers,Page<AdminUserDto>>(access).Handle(new(null,null,null),()=>repo.Users(null,null,null,1,20,default),default);check(list.Total>=6,"UserAdmin can list users through CQRS permission behavior");
   await Denied(()=>access.Demand(AdminPermissions.RolesWrite,true,default),"UserAdmin cannot grant privileged roles");await Denied(()=>access.Demand(AdminPermissions.AuditRead,false,default),"UserAdmin cannot read audit");
   var target=(await repo.User(root,default)).User;await Denied(()=>repo.ChangeUser(root,true,target.Version,"Test staff protection",Guid.NewGuid().ToString(),default),"UserAdmin cannot disable platform staff");
   var user=(await repo.User(ordinary,default)).User;check((await repo.ChangeUser(ordinary,true,user.Version,"Test ordinary suspension",Guid.NewGuid().ToString(),default)).Disabled,"UserAdmin can suspend ordinary account");
  });
  await With(moderator,async(repo,access,db)=>{await access.Demand(AdminPermissions.AppsRead,false,default);check(true,"Moderator can inspect apps");await Denied(()=>access.Demand(AdminPermissions.AppsWrite,true,default),"Moderator cannot publish or upload store artifacts");await Denied(()=>access.Demand(AdminPermissions.UsersRead,false,default),"Moderator cannot inspect user identities");await Denied(()=>access.Demand(AdminPermissions.UsersWrite,true,default),"Moderator cannot mutate users");});
  await With(auditor,async(repo,access,db)=>{await access.Demand(AdminPermissions.AuditRead,false,default);check((await repo.Audit(null,null,1,20,default)).Total>0,"Auditor can inspect persisted audit");await Denied(()=>access.Demand(AdminPermissions.UsersWrite,true,default),"Auditor cannot mutate users");});
  await With(root,async(repo,access,db)=>{
   var target=(await repo.User(ordinary,default)).User;var before=await db.Users.Where(x=>x.Id==ordinary).Select(x=>x.SecurityStamp).SingleAsync();var result=await repo.ChangeRoles(ordinary,["Moderator"],target.Version,"Test staff promotion",Guid.NewGuid().ToString(),default);check(result.Roles.SequenceEqual(["Moderator"]),"Root can assign platform role");check(before!=await db.Users.Where(x=>x.Id==ordinary).Select(x=>x.SecurityStamp).SingleAsync(),"Role changes immediately rotate security stamp");
   result=await repo.ChangeRoles(ordinary,["Moderator","Auditor"],result.Version,"Test preserving existing role",Guid.NewGuid().ToString(),default);check(result.Roles.Length==2,"Existing role survives additional grant without EF duplicate tracking");
   result=await repo.RevokeSessions(ordinary,result.Version,"Test session revocation",Guid.NewGuid().ToString(),default);check(result.Version!=target.Version,"Session revocation changes concurrency token");
   await Denied(()=>repo.Users(null,null,null,0,20,default),"Invalid pagination rejected",422);
  });
  await With(root,async(repo,access,db)=>{var actor=await db.Users.SingleAsync(x=>x.Id==root);actor.SecurityStamp=Guid.NewGuid().ToString();await db.SaveChangesAsync();await Denied(()=>access.Demand(AdminPermissions.UsersWrite,true,default),"Actor stamp rechecked after invalidation");});
  // Two concurrent changes with the same version cannot both commit.
  string original="";await With(root,async(repo,access,db)=>original=(await repo.User(manager,default)).User.Version);
  async Task<int> Attempt(bool disabled){try{await With(root,async(repo,access,db)=>{await repo.ChangeUser(manager,disabled,original,"Concurrent status test",Guid.NewGuid().ToString(),default);});return 200;}catch(AppException e){return e.Status;}}
  var results=await Task.WhenAll(Attempt(true),Attempt(false));check(results.Count(x=>x==200)==1&&results.Count(x=>x==409)==1,"Serialized mutations reject concurrent stale write");
 }
 private sealed record TestSession(Guid UserId,string SecurityStamp):IAdminSession {public bool Mfa=>true;public DateTime AuthenticatedAt=>DateTime.UtcNow;public string TraceId=>"admin-security-tests";}
}