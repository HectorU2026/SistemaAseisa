using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.DA;
public interface IBitacoraOperacionesDA{Task<BitacoraResponse> Consultar(int empresa,bool soloFinanzas,BitacoraFiltro filtro,CancellationToken ct);}
