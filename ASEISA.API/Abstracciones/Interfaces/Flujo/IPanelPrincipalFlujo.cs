using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IPanelPrincipalFlujo{Task<PanelPrincipalResponse> Consultar(int empresa,PermisosPanel permisos,CancellationToken ct);}
