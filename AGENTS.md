# Instrucciones del proyecto

## Proyecto
Juego original de carreras de karts estilo arcade en 3D.

## Tecnología
- Godot 4 .NET
- C#
- SDK de .NET compatible con la versión de Godot seleccionada
- Blender para los recursos (assets) 3D

## Arquitectura
- Mantener la lógica del juego separada del código específico de Godot.
- Utilizar componentes modulares y reutilizables.
- Evitar scripts monolíticos.
- Priorizar la composición frente a la herencia innecesaria.
- Mantener los datos de configuración separados de la lógica del juego.
- Utilizar C# tipado siempre que sea posible.

## Directrices de Godot
- Utilizar las API de C# para Godot.
- Seguir las convenciones de nodos y escenas de Godot.
- Evitar el uso innecesario de GDScript.
- No modificar los archivos generados por Godot.
- Mantener las escenas y los scripts organizados.

## Calidad del código
- Utilizar nombres descriptivos.
- Seguir las convenciones de nomenclatura de C#.
- Documentar los sistemas complejos.
- Evitar la duplicación de lógica.
- No introducir dependencias sin una justificación.

## Validación
- Compilar el proyecto tras realizar cambios significativos.
- Resolver los errores de compilación antes de dar por finalizada una tarea.
- Probar los cambios en la jugabilidad dentro de Godot.
- Nunca asumir que el código compila sin haberlo verificado.

## Importante
Preservar la funcionalidad existente del juego.
No reescribir sistemas que ya funcionan correctamente sin una razón clara.
