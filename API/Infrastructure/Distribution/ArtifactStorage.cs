using System.Buffers.Binary;
using System.IO.Compression;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Apazone.Application.Abstractions;
using Apazone.Application.Distribution;
using Apazone.Domain.Distribution;
using Apazone.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
namespace Apazone.Infrastructure.Distribution;
public sealed class ArtifactStorage(ApazoneDbContext db,IConfiguration config,IHostEnvironment environment):IArtifactStorage
{
 private string Root
 {
  get{var configured=config["Distribution:StorageRoot"];if(!environment.IsDevelopment()&&(string.IsNullOrWhiteSpace(configured)||!Path.IsPathFullyQualified(configured)))throw new AppException("storage_unconfigured","فضای فایل‌ها تنظیم نشده است.",503);var path=Path.GetFullPath(configured??Path.Combine(environment.ContentRootPath,"../../.local/artifacts"));if(!environment.IsDevelopment()&&(path.Equals(Path.GetFullPath(environment.ContentRootPath).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase)||path.StartsWith(Path.GetFullPath(environment.ContentRootPath).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))throw new AppException("unsafe_storage","فضای فایل باید خارج از پوشه عمومی برنامه باشد.",503);return path;}
 }
 public string PathFor(string key){if(!System.Text.RegularExpressions.Regex.IsMatch(key,"^[a-f0-9]{32}$"))throw new InvalidOperationException("Invalid storage key");return Path.Combine(Root,key);}
 public async Task<ArtifactDto> Upload(Stream source,string fileName,bool demo,Guid actor,CancellationToken ct)
 {
  fileName=Path.GetFileName(fileName.Replace('\\','/'));if(fileName.Length is <1 or >200||fileName.Any(char.IsControl))throw new AppException("invalid_file","نام فایل معتبر نیست.",422);
  var extension=Path.GetExtension(fileName).ToLowerInvariant();if(demo&&(!environment.IsDevelopment()||extension!=".png"))throw new AppException("demo_disabled","فایل نمونه PNG فقط در محیط توسعه مجاز است.",422);
  if(!demo&&!new[]{".apk",".exe",".msi",".msix",".zip"}.Contains(extension))throw new AppException("invalid_file","نوع فایل نصب پشتیبانی نمی‌شود.",422);
  if(!demo&&string.IsNullOrWhiteSpace(config["Distribution:ClamAvHost"]))throw new AppException("scanner_unconfigured","برای آپلود فایل نصب واقعی، اسکنر ClamAV باید تنظیم شود؛ فایل آزمایشی PNG را با گزینه نمونه انتخاب کنید.",503);
  Directory.CreateDirectory(Root);var key=Guid.NewGuid().ToString("N");var path=PathFor(key);var persisted=false;
  try
  {
   long size=0;using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);await using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true))
   {var buffer=new byte[65536];int read;while((read=await source.ReadAsync(buffer,ct))>0){size+=read;if(size>64L*1024*1024)throw new AppException("file_too_large","حداکثر حجم فایل ۶۴ مگابایت است.",413);hash.AppendData(buffer,0,read);await output.WriteAsync(buffer.AsMemory(0,read),ct);}}
   if(size<24)throw new AppException("invalid_file","فایل خالی یا نامعتبر است.",422);
   await using(var input=File.OpenRead(path))
   {
    var header=new byte[24];await input.ReadExactlyAsync(header,ct);
    if(demo){if(!header.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})||Encoding.ASCII.GetString(header,12,4)!="IHDR"||BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(16,4)) is <1 or >4096||BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(20,4)) is <1 or >4096)throw new AppException("invalid_image","تصویر PNG معتبر با ابعاد حداکثر ۴۰۹۶ لازم است.",422);}
    else if(extension==".exe"&&(header[0]!=77||header[1]!=90))throw new AppException("invalid_file","ساختار فایل EXE معتبر نیست.",422);
    else if(extension==".msi"&&!header.AsSpan(0,8).SequenceEqual(new byte[]{208,207,17,224,161,177,26,225}))throw new AppException("invalid_file","ساختار فایل MSI معتبر نیست.",422);
    else if(extension is ".apk" or ".zip" or ".msix")
    {try{input.Position=0;using var zip=new ZipArchive(input,ZipArchiveMode.Read,true);if(zip.Entries.Count is <1 or >20000||zip.Entries.Sum(x=>x.Length)>2L*1024*1024*1024||(extension==".apk"&&zip.GetEntry("AndroidManifest.xml")==null))throw new InvalidDataException();}catch(InvalidDataException){throw new AppException("invalid_archive","ساختار بسته معتبر نیست.",422);}}
   }
   if(!demo)await Scan(path,ct);
   var artifact=new StoreArtifact{StorageKey=key,FileName=fileName,ContentType=demo?"image/png":"application/octet-stream",Sha256=Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),SizeBytes=size,IsDemo=demo,UploadedBy=actor};db.StoreArtifacts.Add(artifact);await db.SaveChangesAsync(ct);persisted=true;return new(artifact.Id,fileName,artifact.ContentType,artifact.Sha256,size,demo);
  }
  finally{if(!persisted&&File.Exists(path))File.Delete(path);}
 }
 private async Task Scan(string path,CancellationToken ct)
 {
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(90));var token=timeout.Token;
  try
  {
   using var client=new TcpClient();await client.ConnectAsync(config["Distribution:ClamAvHost"]!,config.GetValue<int?>("Distribution:ClamAvPort")??3310,token);await using var network=client.GetStream();await network.WriteAsync("zINSTREAM\0"u8.ToArray(),token);await using var file=File.OpenRead(path);var buffer=new byte[65536];var length=new byte[4];int read;
   while((read=await file.ReadAsync(buffer,token))>0){BinaryPrimitives.WriteInt32BigEndian(length,read);await network.WriteAsync(length,token);await network.WriteAsync(buffer.AsMemory(0,read),token);}await network.WriteAsync(new byte[4],token);
   var result=new List<byte>();var one=new byte[1];while(result.Count<1024&&await network.ReadAsync(one,token)>0&&one[0]!=0&&one[0]!=10)result.Add(one[0]);var message=Encoding.UTF8.GetString(result.ToArray()).Trim();
   if(message.EndsWith(" FOUND",StringComparison.Ordinal))throw new AppException("malware_detected","اسکنر فایل را رد کرد؛ فایل منتشر نشد.",422);if(message!="stream: OK")throw new AppException("scan_failed","اسکن فایل کامل نشد؛ انتشار مجاز نیست.",503);
  }
  catch(AppException){throw;}catch(Exception e)when(e is SocketException or IOException or OperationCanceledException){if(ct.IsCancellationRequested)throw;throw new AppException("scanner_unavailable","اسکنر در دسترس نیست؛ فایل منتشر نشد.",503);}
 }
}