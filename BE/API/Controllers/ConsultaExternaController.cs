using API.Services;
using API.Attributes;
using AppLogic;
using DTO;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // tasks 79 a 81: consultas externas de clima y elevación
    [Route("api/[controller]")]
    [ApiController]
    public class ConsultaExternaController : ControllerBase
    {
        // GET api/ConsultaExterna/5
        [HttpGet("{idPropiedad:int}")]
        [RequireRole((int)RolEnum.Ingeniero, (int)RolEnum.Administrador)]
        public async Task<ApiResponse> Consultar(int idPropiedad)
        {
            var response = new ApiResponse();
            try
            {
                var manager = new ConsultaExternaManager();
                response.Data = await manager.ConsultarAsync(idPropiedad);
                response.Result = "ok";
                response.Message = "Clima y elevación del punto registrado de la finca.";
            }
            catch (Exception ex)
            {
                response.Result = "error";
                response.Message = MensajeError.Para(ex);
            }
            return response;
        }
    }
}
