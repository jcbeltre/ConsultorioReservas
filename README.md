# Sistema de Reservas – Consultorio Médico Salud Plus

Aplicación de escritorio en C# (Windows Forms, .NET Framework 4.7.2) con SQL Server.
Sirve para gestionar las citas de un consultorio médico sin choques de horario.

## 1. Cómo ponerlo a funcionar

1. **Base de datos**: abre `BaseDatos/ConsultorioDB.sql` en SQL Server Management Studio y ejecútalo completo (F5).
   El script crea la base `ConsultorioDB`, las tablas, los procedimientos almacenados y datos de prueba. Puedes volver a ejecutarlo cuando quieras, porque borra la base y la crea de nuevo.
2. **Cadena de conexión**: en `Consultorio.Presentacion/App.config` cambia `Data Source` por el nombre de tu instancia, por ejemplo `.\SQLEXPRESS`, `localhost` o `(localdb)\MSSQLLocalDB`.
3. **Correo**: en el mismo `App.config` llena `Smtp.Usuario`, `Smtp.Contrasena` y `Smtp.Remitente`.
   - Con Gmail tienes que activar la verificación en 2 pasos y crear una *contraseña de aplicación* de 16 letras.
   - Si no hay credenciales, la reserva se guarda igual y el formulario muestra el aviso de que no se pudo enviar el correo.
4. Abre `ConsultorioReservas.sln` en Visual Studio 2019 o 2022, marca **Consultorio.Presentacion** como proyecto de inicio y pulsa F5.

| Usuario de prueba | Contraseña | Rol |
|---|---|---|
| admin@consultorio.com | Admin123* | Administrador |
| maria@correo.com | Cliente123* | Cliente |
| jose@correo.com | Cliente123* | Cliente |

## 2. Arquitectura en capas

```
Consultorio.Presentacion  (UI: formularios Frm*, sin SQL)
        │
Consultorio.Negocio       (reglas: horario, duración, roles, hash, correo)
        │
Consultorio.Datos         (DAL: solo procedimientos almacenados + SqlParameter)
        │
Consultorio.Entidades     (POCO: Usuario, Servicio, Reserva + SesionActiva)
```

## 3. Patrones de diseño

| Patrón | Dónde |
|---|---|
| **Repository** | `IUsuarioRepository`, `IServicioRepository` e `IReservaRepository` con sus clases concretas (`Consultorio.Datos/Repositorios`) |
| **Factory** | `RepositorioFactory` crea los repositorios, `SqlConexionFactory` crea una conexión nueva en cada operación y `NotificadorFactory` elige el notificador de correo |
| **Singleton** | `SesionActiva.Instancia` guarda el usuario autenticado. No se usa para mantener una conexión SQL abierta |

## 4. Reglas de negocio

- **Sin traslapes**: una reserva ocupa el rango `[inicio, inicio + duración)`. Choca con otra si `inicioExistente < finNuevo` y `finExistente > inicioNuevo`, y solo cuentan las reservas *Confirmadas*.
  La regla se valida en `sp_RegistrarReserva` y en `sp_ModificarReserva` dentro de una transacción con `UPDLOCK, HOLDLOCK`. Al reprogramar, la validación excluye la propia reserva.
- Un mismo paciente tampoco puede tener dos citas a la misma hora.
- No se puede reservar en fechas u horas pasadas, ni los domingos, ni fuera del horario de atención (8:00 a 18:00, configurable en `App.config`).
- Los servicios inactivos no aparecen para nuevas reservas.
- Cancelar cambia el estado a *Cancelada* y no borra el registro, así el horario queda libre.
- Las contraseñas se guardan con hash SHA-256.
- **Cliente**: solo ve, crea, reprograma o cancela sus propias reservas.
- **Administrador**: tiene acceso a todo y además puede marcar citas como *Completadas*.

## 5. Procedimientos almacenados

- Obligatorios: `sp_RegistrarReserva`, `sp_ModificarReserva` y `sp_ReporteReservas`.
- Adicionales:
  - `sp_VerificarDisponibilidad`
  - `sp_Usuario_*` (Login, Listar, ObtenerPorId, Insertar, Actualizar, CambiarEstado)
  - `sp_Servicio_*` (Listar, ObtenerPorId, Insertar, Actualizar, Eliminar)
  - `sp_Reserva_Listar` y `sp_Reserva_ObtenerPorId`

> Nota: las columnas se llaman `Contrasena`, `Descripcion` y `Duracion`, sin tilde, para evitar problemas de codificación en scripts y en el código.

## 6. Formularios

| Formulario | Qué hace |
|---|---|
| FrmLogin / FrmRegistro | Inicio de sesión y registro rápido de pacientes |
| FrmPrincipal | Menú lateral según el rol, usuario conectado y su rol |
| FrmInicio | Indicadores rápidos y próximas citas |
| FrmReservas | Crear, verificar disponibilidad, reprogramar, cancelar y completar citas, con filtros y paginación |
| FrmServicios | CRUD de servicios (solo administrador) |
| FrmUsuarios | CRUD de usuarios y roles (solo administrador) |
| FrmReportes | Filtros por fecha, paciente y estado; indicadores; gráfico de reservas por servicio y gráfico de dona por estado |

Los formularios se construyen por código con un tema común (`Tema.cs`) para que todo el diseño sea uniforme. Para verlos en Visual Studio usa *Ver código* (F7).
