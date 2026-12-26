# Semilla Digital · Pagos por Servicios Ambientales

[![CI](../../actions/workflows/ci.yml/badge.svg)](../../actions/workflows/ci.yml)

Sistema web para gestionar un programa de Pagos por Servicios Ambientales (PSA) en Costa Rica: el propietario registra su finca, un ingeniero forestal la visita y la evalúa, y el administrador activa el plan que genera el pago mensual. Los pagos son simulados.

![Panel del administrador](docs/capturas/panel.jpg)

| Evaluación técnica | Simulador de pago |
|---|---|
| ![Evaluación técnica](docs/capturas/evaluacion.jpg) | ![Simulador de pago](docs/capturas/simulador.jpg) |
| **Planes de pago** | **Parámetros del cálculo** |
| ![Planes de pago](docs/capturas/pagos.jpg) | ![Parámetros](docs/capturas/parametros.jpg) |

## Qué hace

**Propietario:** registra fincas con ubicación en el mapa y fotografías, sigue su estado, corrige y reenvía las rechazadas, consulta sus pagos con el desglose del cálculo y simula un pago antes de registrar.

**Ingeniero forestal:** toma fincas de la cola o acepta las que le asignan, compara lo declarado con lo que observa, adjunta evidencias, consulta clima y elevación del punto, y aprueba o rechaza.

**Administrador:** aprueba ingenieros, gestiona usuarios, asigna y reasigna visitas, activa planes, genera los pagos del mes, cambia los parámetros del cálculo y los catálogos, y revisa el reporte financiero y la bitácora.

```mermaid
stateDiagram-v2
    [*] --> PendienteEvaluacion: el propietario envía la finca
    PendienteEvaluacion --> Asignada: la toma un ingeniero o la asigna el administrador
    Asignada --> PendienteEvaluacion: el ingeniero declina
    Asignada --> EnEvaluacion: primera versión técnica guardada
    EnEvaluacion --> Aprobada
    EnEvaluacion --> Rechazada
    Rechazada --> PendienteEvaluacion: corrección y reenvío
    Aprobada --> Activa: el administrador activa el plan
```

## Cómo está hecho

| Capa | Tecnología |
|---|---|
| Sitio (`FE/FE_PSA.Web`) | ASP.NET Core MVC, .NET 10, Bootstrap 5, jQuery, Leaflet |
| API (`BE/API`) | ASP.NET Core Web API, JWT, Swagger |
| Lógica (`BE/AppLogic`) | Reglas de negocio y cálculo del pago |
| Datos (`BE/DataAccess`) | ADO.NET con procedimientos almacenados |
| Base (`BE/Database`) | SQL Server 2022 |
| Servicios externos | Cloudinary (fotos), Open-Meteo (clima y elevación), OpenStreetMap (mapa), Azure Communication Services (correo) |

```mermaid
flowchart LR
    Navegador --> FE[FE MVC]
    FE -- token de la sesión --> API
    API --> AppLogic --> DataAccess -- procedimientos --> SQL[(SQL Server)]
```

Algunas decisiones:

- **El cálculo del pago vive en un solo lugar** (`AppLogic`). Lo usan la aprobación, el historial y el simulador, y cada plan guarda la versión de los parámetros con que se calculó: cambiar la tarifa no altera los planes activos.
- **La declaración del propietario nunca se modifica.** La evaluación se guarda como una versión técnica aparte, y así se puede mostrar qué cambió y quién lo cambió.
- **La identidad sale del token firmado**, no de lo que envíe el navegador, y los procedimientos vuelven a validar que la cuenta siga activa y tenga el rol.
- **Las acciones importantes quedan en una bitácora** que no se puede editar ni borrar (lo impide un trigger).
- Las contraseñas se guardan con BCrypt y, tras cinco intentos fallidos, el correo queda bloqueado 15 minutos. El registro y la recuperación usan un código de un solo uso con vencimiento e intentos limitados.

## Cómo correrlo

Requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/download) y [Docker](https://www.docker.com/).

1. Levantar la base. El servicio `instalar` crea las tablas, los procedimientos y los datos de demostración:

   ```bash
   cp .env.example .env        # cambie la clave
   docker compose up -d
   docker compose logs -f instalar   # termina con "Base SemillaDigital lista."
   ```

2. Guardar la conexión fuera del repositorio, con la misma clave del `.env`:

   ```bash
   dotnet user-secrets --project BE/API set "ConnectionStrings:DefaultConnection" "Server=localhost,14333;Database=SemillaDigital;User Id=sa;Password=SU_CLAVE;TrustServerCertificate=True"
   ```

3. Correr el API y el sitio, cada uno en su terminal (o abrir `SemillaDigital.slnx` en Rider o Visual Studio y correr los dos proyectos):

   ```bash
   dotnet dev-certs https --trust    # solo la primera vez
   dotnet run --project BE/API --launch-profile https
   dotnet run --project FE/FE_PSA.Web
   ```

El sitio queda en http://localhost:5041 y Swagger en https://localhost:7266/swagger.

Cuentas de demostración, todas con la clave `Demo2026!`:

| Correo | Rol |
|---|---|
| admin@example.com | Administrador |
| laura.campos@example.com | Ingeniera forestal |
| diego.araya@example.com | Ingeniero forestal |
| ana.rojas@example.com | Propietaria |
| carmen.solis@example.com | Propietaria con una finca rechazada |

### Configuración opcional

Se guarda igual que la conexión, con `dotnet user-secrets --project BE/API` o `--project FE/FE_PSA.Web`.

| Clave | Dónde | Para qué |
|---|---|---|
| `Cloudinary:CloudName`, `Cloudinary:UploadPreset` | FE | Subir fotografías ([detalle](docs/fotos.md)) |
| `Correo:ConnectionString`, `Correo:Remitente` | API | Enviar los códigos por correo. Sin esto, el código sale en la consola del API |
| `Sitio:Origenes` | API | Direcciones desde las que el navegador puede llamar al API. Por defecto, `http://localhost:5041` |
| `Seguridad:ClaveJwt` | API | Firma de los tokens, mínimo 32 caracteres. Obligatoria fuera de desarrollo |
| `PagosMensuales:Habilitado`, `PagosMensuales:IdCuentaAdministrador` | API | Generar los pagos solos cada mes |

## Pruebas

```bash
dotnet test BE/Pruebas
dotnet test BE/Pruebas.Integracion
```

Las unitarias cubren el cálculo y las reglas; las de integración levantan el API completo. Las que usan la base (inicio de sesión y el recorrido de una finca de principio a fin) se omiten si no existe la variable `PRUEBAS_SQL` con la cadena de conexión. En GitHub Actions corren todas contra un SQL Server en contenedor.

## Equipo

Proyecto Integrador 2, Universidad Cenfotec, 2026. Trabajado con Scrum en Azure DevOps.

- **Steven Méndez** · QA y desarrollo
- **Andrés Vargas** · Desarrollo
- **Lindsay Quirós** · Scrum Master y desarrollo
- **Emanuel Wong** · Product Owner y desarrollo

Este repositorio parte de la entrega del equipo. Steven Méndez hizo en el curso el registro con código de verificación, la recuperación de contraseña, la comparación entre lo declarado y lo evaluado, las evidencias fotográficas, la consulta de clima y elevación, el reporte del ingeniero y las pruebas automáticas. Después de la entrega, y fuera del trabajo del equipo, se terminó en este repositorio lo que había quedado pendiente: los paneles de los tres roles, la administración de fincas, pagos, parámetros y catálogos, el reenvío de fincas rechazadas, el simulador, la sesión con token y la instalación de la base con Docker.
