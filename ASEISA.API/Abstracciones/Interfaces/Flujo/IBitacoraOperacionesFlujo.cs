using Abstracciones.Modelos;
namespace Abstracciones.Interfaces.Flujo;
public interface IBitacoraOperacionesFlujo{Task<BitacoraResponse> Consultar(int empresa,bool soloFinanzas,BitacoraFiltro filtro,CancellationToken ct);}
