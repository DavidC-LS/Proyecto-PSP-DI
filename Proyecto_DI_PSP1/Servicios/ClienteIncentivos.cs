using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using Comunicacion;

namespace Proyecto_DI_PSP1.Servicios;

//	Es el cliente de la tubería. Envía la petición a la App 2 y recibe la respuesta.
public static class ClienteIncentivos
{
    public static async Task<RespuestaIncentivo> EnviarAsync(PeticionIncentivo peticion)
    {   //	Cancela el intercambio si supera los 8 segundos.
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(8));
       
        //Se conecta a la tuberia.
        using var pipe = new NamedPipeClientStream(".", CanalTaller.Nombre, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(limite.Token);
        
        //Convierte la petición a JSON y la envía en una sola línea.
        using var escritor = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
        using var lector = new StreamReader(pipe, leaveOpen: true);
        await escritor.WriteLineAsync(JsonSerializer.Serialize(peticion).AsMemory(), limite.Token);
        
        //	Lee una línea con la respuesta de la App 2.
        string json = await lector.ReadLineAsync(limite.Token)
            ?? throw new IOException("El procesador cerró la conexión sin responder.");
        var respuesta = JsonSerializer.Deserialize<RespuestaIncentivo>(json);
        //	Comprueba que el IdPeticion de la respuesta coincide con el enviado.
        if (respuesta is null || respuesta.IdPeticion != peticion.IdPeticion)
            throw new IOException("La respuesta no corresponde a la petición enviada.");

        return respuesta;
    }
}
