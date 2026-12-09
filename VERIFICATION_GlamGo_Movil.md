# VERIFICATION.md
# Informe de pruebas técnicas – Aplicación móvil GlamGo

**Proyecto:** GlamGo  
**Componente evaluado:** Aplicación móvil del cliente  
**Integrantes:** Ruben Alberto Gonzalez Camargo y Xitzia Aimara Gpe. Fierro Rivera  
**Entregable:** 7 – MEDIR – Informe de pruebas técnicas  
**Fecha:** 8 de diciembre de 2026

---

## 1. Objetivo

Este documento tiene como propósito organizar las pruebas técnicas de la aplicación móvil GlamGo, enfocándose únicamente en las funciones que utiliza el cliente desde su dispositivo móvil. Se busca comprobar que la aplicación permita explorar servicios de belleza, consultar información de los negocios y solicitar citas de manera correcta.

Se registran los casos de prueba, los resultados esperados, el espacio para documentar los resultados obtenidos, las evidencias y las incidencias que puedan surgir durante las verificaciones.

**Importante:** Los casos de este documento son una guía de verificación para la aplicación móvil. Cuando no se cuenta con una ejecución o captura que compruebe el resultado, se indica como pendiente; no se considera una prueba aprobada sin evidencia.

## 2. Alcance de las pruebas

Las pruebas abarcan exclusivamente la aplicación móvil destinada al cliente.

### Funciones incluidas

- Registro e inicio de sesión.
- Navegación por la aplicación.
- Consulta de categorías de belleza.
- Búsqueda y filtrado de servicios o negocios.
- Consulta de perfiles de negocios.
- Visualización de servicios, precios, fotografías y reseñas.
- Selección de fecha y horario.
- Solicitud de citas.
- Consulta de citas o reservaciones del cliente.

### Fuera del alcance

No se incluyen las pruebas del panel web de negocios, del panel administrativo ni de las funciones internas de administración. Tampoco se consideran como pruebas de la aplicación móvil las verificaciones realizadas únicamente desde navegador o herramientas de escritorio.

## 3. Entornos de prueba

| Entorno | Descripción | Evidencia requerida |
|---|---|---|
| Debug | Versión de desarrollo ejecutada desde el entorno de programación o dispositivo de pruebas. | Capturas de la aplicación, consola y resultados de las pruebas. |
| Release | Versión compilada para distribución o instalada en un dispositivo de prueba. | Capturas de la versión instalada y resultados de los casos ejecutados. |

Los resultados deben registrarse por separado para Debug y Release. Si una prueba todavía no se ha ejecutado en alguno de los entornos, su estado debe permanecer como **Pendiente**.

## 4. Casos de prueba funcionales

Los siguientes casos corresponden al flujo de uso del cliente en la aplicación móvil.

| ID | Caso de prueba | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|
| MOV-01 | Registro de cliente | La aplicación permite completar el registro con datos válidos. | Por registrar | Pendiente |
| MOV-02 | Inicio de sesión | El cliente puede ingresar con sus credenciales válidas. | Por registrar | Pendiente |
| MOV-03 | Validación de credenciales | La aplicación muestra un mensaje cuando los datos de acceso son incorrectos. | Por registrar | Pendiente |
| MOV-04 | Navegación principal | El cliente puede desplazarse entre las secciones disponibles. | Por registrar | Pendiente |
| MOV-05 | Consulta de categorías | Se muestran las categorías de servicios de belleza disponibles. | Por registrar | Pendiente |
| MOV-06 | Búsqueda de negocios o servicios | Se muestran resultados relacionados con la búsqueda realizada. | Por registrar | Pendiente |
| MOV-07 | Filtros de búsqueda | Los resultados se ajustan a los filtros seleccionados. | Por registrar | Pendiente |
| MOV-08 | Perfil del negocio | Se muestra la información del negocio seleccionado. | Por registrar | Pendiente |
| MOV-09 | Consulta de servicios y precios | Se muestran los servicios y sus precios correspondientes. | Por registrar | Pendiente |
| MOV-10 | Consulta de fotografías y reseñas | Se visualizan las fotografías y opiniones disponibles. | Por registrar | Pendiente |
| MOV-11 | Selección de fecha y horario | El cliente puede seleccionar una fecha y un horario disponible. | Por registrar | Pendiente |
| MOV-12 | Solicitud de cita | La aplicación permite enviar la solicitud de cita con la información seleccionada. | Por registrar | Pendiente |
| MOV-13 | Consulta de reservaciones | El cliente puede consultar la información de sus citas. | Por registrar | Pendiente |
| MOV-14 | Cierre de sesión | La aplicación cierra la sesión y regresa al acceso o pantalla pública correspondiente. | Por registrar | Pendiente |

## 5. Pruebas de integración

Estas pruebas permiten verificar la comunicación de la aplicación móvil con los servicios que necesita para funcionar. Deben ejecutarse desde la aplicación o mediante pruebas automatizadas del proyecto móvil, no únicamente desde el panel web.

| ID | Caso de prueba | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|
| INT-01 | Comunicación de la aplicación con el servicio de autenticación | La aplicación envía los datos y recibe una respuesta correcta. | Por registrar | Pendiente |
| INT-02 | Consulta de categorías y negocios | La aplicación recibe y muestra la información disponible. | Por registrar | Pendiente |
| INT-03 | Consulta de servicios y precios | La información recibida corresponde al negocio seleccionado. | Por registrar | Pendiente |
| INT-04 | Envío de solicitud de cita | La solicitud se envía y se recibe una respuesta que indique su resultado. | Por registrar | Pendiente |
| INT-05 | Consulta de citas del cliente | Se muestran las reservaciones asociadas a la cuenta del cliente. | Por registrar | Pendiente |
| INT-06 | Manejo de errores de conexión | La aplicación informa cuando no puede comunicarse con el servicio. | Por registrar | Pendiente |

## 6. Pruebas de seguridad y permisos

Se deben comprobar las medidas de protección relacionadas con la cuenta y la información del cliente.

| ID | Verificación | Resultado esperado | Resultado obtenido | Estado |
|---|---|---|---|---|
| SEG-01 | Acceso sin iniciar sesión | Las funciones privadas solicitan autenticación. | Por registrar | Pendiente |
| SEG-02 | Acceso con credenciales incorrectas | La aplicación rechaza el acceso y muestra un mensaje. | Por registrar | Pendiente |
| SEG-03 | Protección de información de la cuenta | El cliente únicamente puede consultar su propia información. | Por registrar | Pendiente |
| SEG-04 | Protección de las reservaciones | El cliente no puede consultar ni modificar citas de otra cuenta. | Por registrar | Pendiente |
| SEG-05 | Cierre de sesión | Después de cerrar sesión, no se permite acceder a las secciones privadas sin autenticarse nuevamente. | Por registrar | Pendiente |
| SEG-06 | Permisos del dispositivo | La aplicación solicita únicamente los permisos necesarios para las funciones que utiliza. | Por registrar | Pendiente |

No se debe afirmar que estas verificaciones fueron aprobadas hasta ejecutarlas y guardar sus evidencias. Las pruebas de permisos del dispositivo deben ajustarse a los permisos que realmente solicite la aplicación.

## 7. Verificación en Debug y Release

| Caso | Debug | Release | Evidencia |
|---|---|---|---|
| Registro e inicio de sesión | Pendiente | Pendiente | Captura del flujo y resultado. |
| Consulta de categorías y negocios | Pendiente | Pendiente | Captura de los resultados mostrados. |
| Consulta de servicios y precios | Pendiente | Pendiente | Captura del perfil y catálogo. |
| Selección y solicitud de cita | Pendiente | Pendiente | Captura de la selección y confirmación o respuesta. |
| Consulta de reservaciones | Pendiente | Pendiente | Captura de las citas del cliente. |
| Seguridad y cierre de sesión | Pendiente | Pendiente | Evidencia de acceso permitido y denegado. |

**Criterio:** Una prueba se marca como aprobada únicamente cuando el resultado observado coincide con el esperado. Si no se ejecutó, se mantiene pendiente. Si el resultado no coincide, se registra como fallida y se documenta la incidencia.

## 8. Registro de evidencias

Agregar las capturas de pantalla o archivos que demuestren la ejecución de cada prueba. Se recomienda nombrar las evidencias con el identificador del caso y el entorno.

| Evidencia | Caso relacionado | Descripción |
|---|---|---|
| E-MOV-01 | MOV-01 y MOV-02 | Registro e inicio de sesión en la aplicación móvil. |
| E-MOV-02 | MOV-05, MOV-06 y MOV-07 | Categorías, búsqueda y filtros. |
| E-MOV-03 | MOV-08, MOV-09 y MOV-10 | Perfil del negocio, servicios, precios y reseñas. |
| E-MOV-04 | MOV-11 y MOV-12 | Selección de fecha, horario y solicitud de cita. |
| E-MOV-05 | MOV-13 y MOV-14 | Consulta de reservaciones y cierre de sesión. |
| E-INT-01 | INT-01 a INT-06 | Evidencias de comunicación y respuestas de los servicios. |
| E-SEG-01 | SEG-01 a SEG-06 | Evidencias de autenticación, protección de cuenta y permisos. |

Las evidencias deben agregarse cuando se realicen las pruebas. Esta tabla indica qué archivos hacen falta; no significa que ya existan.

## 9. Registro de incidencias y seguimiento de correcciones

Cuando una prueba falle, se debe registrar el problema, el entorno donde ocurrió, la corrección aplicada y el resultado de volver a ejecutar el caso.

| ID | Caso relacionado | Incidencia encontrada | Corrección realizada | Reprueba / estado |
|---|---|---|---|---|
| INC-01 | Por identificar | Sin incidencias documentadas todavía. | No aplica. | Pendiente de ejecución de pruebas. |

### Procedimiento de seguimiento

1. Identificar el caso de prueba que presentó el problema.
2. Describir qué ocurrió y qué resultado se esperaba.
3. Guardar una captura o registro que demuestre el error.
4. Corregir el problema en la aplicación móvil o en el componente correspondiente.
5. Ejecutar nuevamente el mismo caso.
6. Registrar el nuevo resultado y actualizar su estado.

## 10. Resumen de resultados

| Tipo de prueba | Aprobadas | Fallidas | Pendientes |
|---|---:|---:|---:|
| Funcionales móviles | 0 | 0 | 14 |
| Integración | 0 | 0 | 6 |
| Seguridad y permisos | 0 | 0 | 6 |
| Debug y Release | Por registrar | Por registrar | Por ejecutar |

**Nota:** Los valores anteriores indican que todavía no se han proporcionado evidencias de ejecución para estos casos en este informe. Deben actualizarse después de realizar las pruebas. No representan resultados negativos de la aplicación, sino pruebas sin verificar documentalmente.

## 11. Conclusión

El presente informe establece los casos necesarios para verificar la aplicación móvil GlamGo desde la perspectiva del cliente. Se consideran las funciones principales para explorar negocios y servicios de belleza, consultar información, seleccionar horarios y solicitar citas.

También se contemplan pruebas de integración, seguridad y permisos, además de la verificación en los entornos Debug y Release. Para completar el entregable, será necesario ejecutar los casos, adjuntar capturas o registros como evidencia y actualizar los resultados obtenidos.

De esta manera, el equipo podrá identificar fallas, dar seguimiento a las correcciones y comprobar que las funciones de la aplicación móvil cumplan con los resultados esperados.
