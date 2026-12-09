using System.Threading.Tasks;
using DesarrolloSocial.Datos;

namespace DesarrolloSocial.Controladores
{
    internal class SolicitudesControlador
    {
        private readonly BeneficiarioRepositorio repositorio;

        public SolicitudesControlador(BeneficiarioRepositorio repositorio)
        {
            this.repositorio = repositorio;
        }

        public Task RegistrarSolicitudAsync(
            int beneficiarioId,
            int tipoAyudaId,
            string descripcion,
            decimal? montoSolicitado)
        {
            return repositorio.GuardarSolicitudAsync(
                beneficiarioId,
                tipoAyudaId,
                descripcion,
                montoSolicitado);
        }
    }
}