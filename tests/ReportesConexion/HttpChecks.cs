using System.Diagnostics; using System.Net; using System.Net.Http.Headers; using System.Net.Http.Json;
using System.Security.Claims; using System.Security.Cryptography; using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens; using Microsoft.Data.SqlClient; using Abstracciones.Modelos;
static class HttpChecks
{
 public static async Task Run(string dir,SqlConnectionStringBuilder b,Action<bool,string> caso,string output)
 {
  var key=Convert.ToHexString(RandomNumberGenerator.GetBytes(48));
  string Jwt(int user,int empresa)=>new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("sintetico","sintetico",[new(ClaimTypes.NameIdentifier,user.ToString()),new("Empresa",empresa.ToString()),new("VersionCredencial","0"),new(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString())],expires:DateTime.UtcNow.AddMinutes(10),signingCredentials:new(new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)),SecurityAlgorithms.HmacSha256)));
  var psi=new ProcessStartInfo("dotnet"){WorkingDirectory=Path.GetFullPath(dir),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};psi.ArgumentList.Add(Path.Combine(Path.GetFullPath(dir),"API.dll"));
  psi.Environment["ASPNETCORE_ENVIRONMENT"]="Production";psi.Environment["ASPNETCORE_URLS"]="https://localhost:18692";
  psi.Environment["Kestrel__Certificates__Default__Subject"]="localhost";psi.Environment["Kestrel__Certificates__Default__Store"]="My";psi.Environment["Kestrel__Certificates__Default__Location"]="CurrentUser";
  psi.Environment["ConnectionStrings__BD"]=b.ConnectionString;psi.Environment["Token__key"]=key;psi.Environment["Token__Issuer"]="sintetico";psi.Environment["Token__Audience"]="sintetico";psi.Environment["CorreoEnlaces__EnviosHabilitados"]="false";
  using var proc=Process.Start(psi)!;var stdout=proc.StandardOutput.ReadToEndAsync();var stderr=proc.StandardError.ReadToEndAsync();using var h=new HttpClient{BaseAddress=new Uri("https://localhost:18692")};
  var rutas=new[]{
   ("ObtenerLibroMayor?IdCuentaContable=3&FechaInicio=2026-12-01&FechaFin=2026-12-13","json"),
   ("ObtenerLibroMayor?IdCuentaContable=2&FechaInicio=2026-12-01&FechaFin=2026-12-13","json"),
   ("ObtenerFlujoEfectivo?FechaInicio=2026-12-01&FechaFin=2026-12-13","json"),
   ("ObtenerReporteCuentaPorPagar?FechaCorte=2026-12-13","json"),
   ("ObtenerBalanceComprobacion?FechaInicio=2026-12-01&FechaFin=2026-12-13","json"),
   ("ObtenerEstadoResultados?FechaInicio1=2026-12-01&FechaFin1=2026-12-13","json"),
   ("ObtenerBalanceGeneral?FechaCorte1=2026-12-13","json"),
   ("ExportarLibroMayorPdf?IdCuentaContable=3&FechaInicio=2026-12-01&FechaFin=2026-12-13","pdf"),
   ("ExportarFlujoEfectivoPdf?FechaInicio=2026-12-01&FechaFin=2026-12-13","pdf"),
   ("ExportarCuentasPorPagarPdf?FechaCorte=2026-12-13","pdf"),
   ("ExportarExcel?reporte=libromayor&id_cuenta_contable=3&fecha_inicio=2026-12-01&fecha_fin=2026-12-13","xlsx"),
   ("ExportarExcel?reporte=flujoefectivo&fecha_inicio=2026-12-01&fecha_fin=2026-12-13","xlsx"),
   ("ExportarExcel?reporte=cuentasporpagar&fecha_corte=2026-12-13","xlsx")};
  try{
   bool ready=false;for(int i=0;i<100;i++){try{using var r=await h.GetAsync("/api/Reportes/ObtenerLibroMayor");ready=true;break;}catch(HttpRequestException){await Task.Delay(200);}}caso(ready,"API extraída arrancó en Production");
   var clr=proc.Modules.Cast<ProcessModule>().Single(x=>x.ModuleName.Equals("coreclr.dll",StringComparison.OrdinalIgnoreCase));caso(clr.FileName.Contains(@"\10.0.15\"),"ZIP final ejecuta CoreCLR 10.0.15");
   foreach(var ruta in rutas){using var r=await h.GetAsync("/api/Reportes/"+ruta.Item1);caso(r.StatusCode==HttpStatusCode.Unauthorized,"anónimo 401 "+ruta.Item1.Split('?')[0]);}
   h.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",Jwt(3,1));
   foreach(var ruta in rutas){using var r=await h.GetAsync("/api/Reportes/"+ruta.Item1);caso(r.StatusCode==HttpStatusCode.Forbidden,"Auxiliar 403 "+ruta.Item1.Split('?')[0]);}
   h.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",Jwt(1,1));
   for(int vuelta=0;vuelta<2;vuelta++)foreach(var ruta in rutas){using var r=await h.GetAsync("/api/Reportes/"+ruta.Item1);var bytes=await r.Content.ReadAsByteArrayAsync();caso(r.IsSuccessStatusCode,"HTTP ZIP 200 "+ruta.Item1.Split('?')[0]+" ciclo "+vuelta);
    if(ruta.Item2=="json"){var json=System.Text.Json.JsonDocument.Parse(bytes);caso(json.RootElement.GetProperty("moneda").GetString()=="CRC","HTTP conserva CRC");}
    else{caso(bytes.Length>1000&&(ruta.Item2=="pdf"?System.Text.Encoding.ASCII.GetString(bytes,0,4)=="%PDF":bytes[0]==0x50&&bytes[1]==0x4B),"exportación real "+ruta.Item2);if(vuelta==0)await File.WriteAllBytesAsync(Path.Combine(output,"HTTP-"+ruta.Item1.Split('?')[0]+"-"+Array.IndexOf(rutas,ruta)+"."+ruta.Item2),bytes);}
   }
   h.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",Jwt(2,2));using(var r=await h.GetAsync("/api/Reportes/ObtenerBalanceComprobacion?FechaInicio=2026-12-01&FechaFin=2026-12-13")){var x=await r.Content.ReadFromJsonAsync<BalanceComprobacionResponse>();caso(r.IsSuccessStatusCode&&x?.Detalle.Count==0,"HTTP empresa 2 no recibe movimientos de empresa 1");}
   using(var r=await h.GetAsync("/api/Reportes/ObtenerLibroMayor?IdCuentaContable=3&FechaInicio=2026-12-01&FechaFin=2026-12-13")){caso(!r.IsSuccessStatusCode,"HTTP cuenta ajena rechazada");}
  }finally{if(!proc.HasExited)proc.Kill(true);await proc.WaitForExitAsync();await stdout;await stderr;}
 }
}
