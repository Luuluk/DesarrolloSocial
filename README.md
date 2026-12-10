# Sistema de Gestión de Asistencia Social de Guaminí

Versión 1.1.6

Es una aplicación de escritorio para el área de Desarrollo Social de Guaminí. La hicimos como proyecto final de Programación Orientada a Objetos, a partir de una entrevista que sirvió para entender cómo se registran los pedidos de ayuda y cómo se les hace el seguimiento. Está hecha en C# con Windows Forms y MariaDB.

## Instalación en una PC nueva

1. Instalá **MariaDB Server** y dejá el servicio iniciado. Durante su instalación, elegí el puerto y la contraseña del usuario de MariaDB. Si ya tenés MariaDB funcionando, podés usar esa misma instalación.
2. Descargá [Instalar.exe](Instalar.exe).
3. Abrí el instalador. En **Conectar a MariaDB**, completá los datos de la conexión local. Si usás DBeaver, podés probar la conexión ahí y usar los mismos datos.

   | Campo | Qué va |
   | --- | --- |
   | Usuario | El usuario de MariaDB de esa PC. El formulario propone `root`. |
   | Puerto | El puerto de MariaDB. El formulario propone `3306`. Si tu servidor usa `3307` u otro, poné ese. |
   | Contraseña | La contraseña del usuario de MariaDB que ingresaste arriba. |

4. Cuando termine, abrí **Desarrollo Social** desde el menú Inicio. Elegí tu perfil y entrá con una cuenta de la aplicación.

El instalador es para **Windows x64** y trae el entorno de .NET. DBeaver sirve para revisar y administrar la base. Para que la instalación pueda prepararla, usá una cuenta de MariaDB con permisos para crear el esquema y sus tablas, y para cargar los datos iniciales.

## Desinstalar en Windows

1. Cerrá Desarrollo Social.
2. Abrí **Panel de control → Programas → Programas y características**.
3. Seleccioná **Desarrollo Social de Guaminí** y apretá **Desinstalar**.

La desinstalación quita el programa y su acceso directo. La base `desarrollo_social`, los usuarios y la conexión guardada se conservan. Si instalaste una versión que no aparece en la lista, ejecutá el instalador actualizado para registrar el programa y después desinstalalo desde el Panel de control.

## Cuentas y datos de prueba

Durante la instalación se prepara la base `desarrollo_social`. Si está vacía, se cargan **50 beneficiarios ficticios y 100 solicitudes**, dos para cada beneficiario. Podés ver solicitudes pendientes, aprobadas y rechazadas. Si ya hay beneficiarios o solicitudes, la carga ficticia se omite. Reinstalar conserva los datos y las contraseñas de las cuentas existentes.

| Perfil | Usuario | Contraseña inicial |
| --- | --- | --- |
| Administrador | `admin_guamini` | `AdminGuamini!2026` |
| Empleado | `empleado_guamini` | `EmpleadoGuamini!2026` |

Estas dos cuentas se usan después de elegir el perfil dentro de la aplicación. La pantalla **Conectar a MariaDB** usa la cuenta del servidor. Podés cambiar la conexión guardada desde **Configurar conexión** en la pantalla de perfiles.

## Qué podés hacer

- Crear, buscar y actualizar beneficiarios por nombre, apellido, DNI o localidad. En la ficha ves sus datos y el historial de pedidos.
- Al crear una ficha, completá DNI (hasta 8 dígitos), nombre y apellido (por ejemplo, María José y De la Cruz), localidad, domicilio (por ejemplo, San Martín 123), teléfono de 10 dígitos con código de área y un correo válido. La foto carnet es opcional. Los avisos aparecen en rojo debajo de los campos. El Administrador puede corregir el DNI y eliminar desde la ficha a un beneficiario sin historial.
- Cargar una solicitud indicando el tipo de ayuda y qué necesita la persona. Desde la ficha, el perfil **Empleado** puede aprobar o rechazar solicitudes pendientes, dejando el motivo.
- Registrar una entrega para una solicitud aprobada. Cada solicitud admite una entrega.
- Consultar **Solicitudes** y **Reportes** para filtrar pedidos y revisar los totales por estado.
- Como **Administrador**, podés hacer una copia de seguridad o elegir **Cambiar clave de empleado**. Ingresá el usuario y apretá **Confirmar usuario**. Una vez confirmado, escribí dos veces la nueva contraseña y apretá **Guardar**. Las cuentas iniciales se cargan mediante SQL.
- **Cerrar sesión** vuelve al formulario de ingreso del último perfil. Para elegir el otro perfil, apretá **Volver**.

Usá **Tab** y **Shift + Tab** para recorrer campos y botones. En las grillas, movete con las flechas y usá **Espacio** sobre una celda que tiene un botón. **Tab** te lleva al siguiente control.

## Cómo está armada la base

| Tabla | Qué guarda |
| --- | --- |
| `localidades` | El catálogo de localidades que se usa en las fichas. |
| `beneficiarios` | DNI único, nombre, apellido y datos de contacto. Puede tener una localidad y una foto. |
| `tipos_ayuda` | Los tipos de ayuda disponibles, como alimentaria, medicamentos y económica. |
| `solicitudes` | Los pedidos. Cada uno apunta a un beneficiario y a un tipo de ayuda. Guarda la fecha, el estado y el motivo de la decisión, cuando corresponde. |
| `entregas_ayuda` | La entrega asociada a una solicitud. Guarda la fecha, el detalle y, si corresponde, el monto. |
| `usuarios` | Las cuentas de la aplicación, su perfil, si están activas y los datos necesarios para verificar su contraseña. |
| `cargas_demo` | La marca que evita cargar los datos de prueba más de una vez. |

Si querés preparar la base desde DBeaver, abrí un editor SQL de la conexión MariaDB y ejecutá estos archivos **como scripts**, en este orden.

1. [desarrollo_social.sql](SQL/desarrollo_social.sql) crea la base, las tablas principales y los catálogos.
2. [CrearUsuariosDemo.sql](SQL/CrearUsuariosDemo.sql) crea las cuentas de prueba que falten.
3. [CargarDatosDemo.sql](SQL/CargarDatosDemo.sql) carga los beneficiarios y sus solicitudes en una base vacía.

## Si algo falla

| Si ves esto | Probá esto |
| --- | --- |
| `Connection refused` | Revisá que MariaDB esté iniciado y escuchando en el puerto que pusiste. |
| `Access denied` | Revisá el usuario y la contraseña en DBeaver. Si la conexión funciona, verificá sus permisos sobre `desarrollo_social`. |
| Cambiaste el puerto o la contraseña | Entrá a **Configurar conexión** o elegí **Reintentar** si estás en una pantalla de error. |
| Falla la copia de seguridad | Agregá al `PATH` de Windows la carpeta `bin` de MariaDB que contiene `mariadb-dump.exe`. |

## Archivos del proyecto

| Archivo o carpeta | Qué vas a encontrar |
| --- | --- |
| [Instalar.exe](Instalar.exe) | El instalador de Windows, listo para descargar. |
| [CSharp/](CSharp/) | La solución y el código. Los formularios están en `Vistas`, la conexión y las consultas en `Datos`, y los modelos en `Modelos`. |
| [SQL/](SQL/) | El esquema, las cuentas y la carga de prueba. La aplicación incorpora estos scripts al compilar. |
| [Instalador/](Instalador/) | El código del instalador y el script para volver a generarlo. |
| [DOCS/](DOCS/) | El informe del proyecto, el anexo histórico de la versión 1.1.3 y el manual vigente. El alta de cuentas desde la interfaz que aparece en el anexo se retiró en la 1.1.6. |

## Compilar y generar el instalador

Abrí [CSharp/DesarrolloSocial.slnx](CSharp/DesarrolloSocial.slnx) en Visual Studio con soporte para .NET 10 y la carga **Desarrollo de escritorio de .NET**. Usá **Ctrl + Shift + B** para compilar y **F5** para ejecutar.

Para generar el instalador, usá el SDK y el entorno de escritorio de .NET 10 para Windows x64. Desde PowerShell, en la raíz del proyecto, ejecutá lo siguiente.

```powershell
.\Instalador\Empaquetar.ps1 -Salida .\Instalar.exe
```
