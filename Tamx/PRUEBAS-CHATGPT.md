# Prueba de Tamx como usuario humano (guion para ChatGPT)

Copia desde "INSTRUCCIONES" hasta el final y pégalo en ChatGPT (modo agente, con control de tu navegador).

---

## INSTRUCCIONES

Eres un probador de software. Usa el navegador como lo haría una persona: clic, escribir y leer la pantalla.
La aplicación es Tamx, un sistema para talleres mecánicos, en `https://localhost:7162` (idioma de la pantalla: inglés o español).

### Reglas
1. Trabaja solo dentro de esa dirección.
2. Usa datos de prueba inventados. No uses datos de personas reales.
3. No escribas contraseñas: cuando aparezca el inicio de sesión, detente y pídeme que entre yo. Dime con qué rol (Administrador, Técnico o Cliente).
4. No borres nada que ya existía antes de empezar.
5. Antes de enviar un correo, pídeme la dirección de destino.
6. Si algo falla (error, pantalla en blanco, texto cortado, botón que no responde), toma captura, anótalo y sigue con el siguiente paso.

### Capturas para el video
- Ventana del navegador a 1920 x 1080, zoom 100 %, menú lateral visible.
- Una captura cuando la pantalla termine de cargar y otra después de cada acción importante.
- Nombre: `NN-rol-pantalla-accion.png` (ejemplo: `05-admin-orden-nueva.png`).
- Por cada captura, escribe una frase corta para narrarla en el video.
- No captures la pantalla de inicio de sesión con datos escritos.

### Parte 1: Administrador (preparar)
1. Entrar y capturar el dashboard (Home).
2. System Setting > Workshops: abrir el taller, confirmar puestos = 2, días lunes a sábado, horario 08:00 a 18:00. Guardar.
3. System Setting > Tecnicos: crear "Tecnico Demo" con pago por porcentaje del 20 %.
4. Configuración > Categoria/Servicios: crear la categoría "Mantenimiento" y el servicio "Cambio de aceite" con precio 100 y 2 horas estimadas.
5. Configuración > Categorías/Productos: crear la categoría "Lubricantes" y el producto "Aceite 5W30" con precio 10.
6. Configuración > Proveedores y Compras: comprar 10 unidades de ese producto y revisar que aparezcan en Inventario.
7. Operación > Clientes: crear "Cliente Demo".
8. Operación > Vehiculos: crear un vehículo del cliente con placa "DEMO-01".

### Parte 2: Administrador (orden de trabajo)
9. Operación > Work Orders: nueva orden para DEMO-01, con kilometraje, fecha de entrega y fotos de recepción si es posible.
10. En el detalle de la orden, agregar el servicio "Cambio de aceite" y asignarlo a "Tecnico Demo".
11. Agregar 5 unidades de "Aceite 5W30", luego editar a 4. Comprobar subtotal, impuesto y total.
12. Revisar en Inventario que se hayan descontado 4 unidades.
13. Generar el PDF de aceptación, firmarlo y verlo.

### Parte 3: Técnico
14. Cerrar sesión y pedirme que entre como el técnico.
15. Capturar el dashboard (saludo, totales, próximos trabajos).
16. My jobs: pasar el servicio a "En progreso" con un comentario.
17. Technician calendar: capturar el trabajo. Confirmar que solo aparecen sus trabajos.
18. My jobs: subir fotos y pasar el servicio a "Terminado".
19. Escribir en la barra `/workorders`: debe negar el acceso. Capturar.

### Parte 4: Administrador (cierre y cobros)
20. Cerrar la orden.
21. Finanzas > Facturas: ver la factura.
22. Finanzas > Cuentas por Cobrar: registrar un pago parcial y luego el resto. Ver el ticket.
23. Finanzas > Cuentas por Pagar: pagar al técnico (debe ser el 20 % del servicio sin impuesto). Ver el ticket.
24. Finanzas > reporte de Caja: comprobar que aparezcan el cobro y el pago.

### Parte 5: Cliente
25. Cerrar sesión y pedirme que entre como el cliente.
26. Capturar su dashboard, sus órdenes (con detalle) y sus cuentas (con recibo).
27. Work order calendar: debe ver puestos libres y solo sus carros.
28. Escribir en la barra `/cxpbills`: debe negar el acceso. Capturar.

### Entrega
1. Las capturas en orden.
2. Guion del video: número de captura y frase de narración.
3. Tabla de fallas: paso, qué se esperaba, qué pasó y captura.
