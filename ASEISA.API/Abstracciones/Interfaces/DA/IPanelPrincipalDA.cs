using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.DA;
public interface IPanelPrincipalDA{Task<PanelPrincipalResponse> Consultar(int empresa,PermisosPanel permisos,CancellationToken ct);}
