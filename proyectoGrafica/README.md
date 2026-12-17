# CircuitLab

Simulador vehicular educativo en **C# / Windows Forms / .NET Framework 4.7.2**. Diseña circuitos con primitivas, edita trayectorias y estudia los algoritmos de la segunda unidad. No requiere NuGet ni un motor gráfico externo.

## Ejecutar en Windows

1. Abre `CircuitLab.sln` en Visual Studio con desarrollo de escritorio .NET y el targeting pack de .NET Framework 4.7.2.
2. Selecciona **CircuitLab** como proyecto de inicio y pulsa **F5**.
3. Para una compilación de entrega, usa **Release**. El ejecutable queda en `CircuitLab/bin/Release/CircuitLab.exe`.

También puedes ejecutar el binario ya compilado `artifacts/CircuitLab.exe` en un equipo con .NET Framework 4.7.2 o una versión 4.x posterior compatible. No es una aplicación de consola ni una página web.

Desde Developer Command Prompt de Visual Studio:

```bat
msbuild CircuitLab.sln /p:Configuration=Release
msbuild Tests\CircuitLab.Tests.csproj /p:Configuration=Release
Tests\bin\Release\CircuitLab.Tests.exe
```

## Ejecutar en este equipo Linux

La implementación mantiene el destino Windows Forms solicitado. Para compilar y ejecutarla aquí se utiliza Mono, con `System.Windows.Forms`, `System.Drawing` y `libgdiplus` disponibles:

```bash
bash build.sh
bash iniciar.sh
```

La interfaz necesita una sesión gráfica X11/XWayland accesible. Las pruebas matemáticas y los benchmarks no necesitan pantalla:

```bash
bash test.sh
bash benchmark.sh
bash test-ui.sh  # requiere pantalla; usa DISPLAY de la sesión actual
```

`benchmark.sh` regenera `docs/RESULTADOS.md` con mediciones reales y el circuito de ejemplo. `test-ui.sh` comprueba las interacciones y guarda capturas en `artifacts/ui-tested/`.

## Primer recorrido

Al abrir, aparece un circuito de demostración. Pulsa **Iniciar**, cambia la velocidad y prueba **Pausar** y **Reiniciar**. El coche apunta en la dirección del desplazamiento. Su velocidad se expresa en píxeles de mundo por segundo.

Para diseñar uno desde cero:

1. Pulsa **Nuevo**. El estado anterior se puede recuperar con **Deshacer**.
2. Elige **Añadir puntos de trayectoria** y haz clic en el lienzo.
3. Selecciona **Tramos rectos**, **Bézier** o **B-Spline**.
4. Usa **Seleccionar / mover puntos** para arrastrarlos. Clic derecho o Supr elimina un punto seleccionado.
5. Activa **Cerrar con un tramo recto** si quieres conectar los extremos. **Repetir** reinicia el recorrido al llegar al final; en una ruta abierta el vehículo vuelve al inicio.
6. Añade líneas, circunferencias o elipses arrastrando. Para polígonos, haz clic por vértice y pulsa **Enter** o doble clic para terminar. **Esc** cancela el dibujo pendiente.
7. Cambia el color y activa o desactiva el relleno antes de dibujar. Más abajo en el panel lateral están el ancho de pista, la escala y el color del coche; desplázate por el panel si no aparecen.
8. **Guardar/Abrir** conserva el circuito en JSON. **PNG** exporta el circuito o la perspectiva, según la pestaña activa. **Ctrl+Z**, **Ctrl+Shift+Z**, **Ctrl+S** y **Ctrl+O** ofrecen accesos directos.

Las ediciones de la trayectoria reinician la simulación, para que el vehículo no conserve una distancia inválida. Las primitivas dibujadas decoran el circuito; la trayectoria de conducción se edita mediante sus puntos de control.

## Cinco pestañas

| Pestaña | Qué permite hacer |
|---|---|
| Circuito | Crear primitivas, editar puntos de control, conducir, recortar, guardar, abrir, exportar y deshacer/rehacer. |
| Líneas | Directo, DDA y Bresenham; coordenadas −100…100; pasos adelante/atrás; ejecución automática; tabla de píxeles y cálculo de cada iteración; comparación sobre las mismas coordenadas. |
| Circunferencias y relleno | Punto medio, Bresenham y paramétrico; FloodFill, BoundaryFill y Scanline Seed Fill; parámetros, colores, semilla, contadores y tiempos. |
| Bézier | Añadir, mover, modificar y eliminar controles; Bernstein y De Casteljau superpuestos; muestras; construcción geométrica en t; diferencias y 10 mediciones por método. |
| Perspectiva | Proyección 3D propia de la pista y el vehículo; giro, inclinación y distancia focal ajustables. Comparte la simulación del editor. |

En **Líneas**, Y aumenta hacia arriba. En el editor y los otros laboratorios, Y aumenta hacia abajo, como en un mapa de píxeles. El lienzo del circuito conserva 1200 × 760 coordenadas independientemente del tamaño de ventana.

## Recorte

Selecciona **Ventana de recorte** y arrastra un rectángulo. La casilla **Aplicar recorte** alterna el resultado sin destruir los datos originales. Las líneas utilizan Cohen–Sutherland; los polígonos utilizan Sutherland–Hodgman. La ventana naranja solo afecta a estas dos clases de primitivas. La carretera y el vehículo siguen visibles para poder continuar la simulación.

## Código propio y orientación a objetos

| Carpeta / clase | Responsabilidad |
|---|---|
| `Core/Raster.cs` | Líneas, circunferencias, elipses, buffer de píxeles y rellenos. |
| `Core/Curves.cs` | Bernstein, De Casteljau, niveles de interpolación, De Boor y medición. |
| `Core/Clipping.cs` | Recorte de líneas y polígonos. |
| `Core/Geometry.cs` | Vectores, rectángulos y matrices homogéneas. |
| `Core/Scene.cs` | Modelo `Circuit`, primitivas `Shape`, JSON y `VehicleSimulation` por longitud de arco. |
| `Rendering/Surface.cs` | Rasterización en memoria y presentación del bitmap. |
| `Rendering/SceneRenderer.cs` | Circuito, vehículo construido con polígonos y proyección en perspectiva. |
| `UI/` | Formularios, herramientas de ratón y laboratorios independientes. |
| `Tests/` | Pruebas matemáticas, interacciones y benchmarks reproducibles. |

No se utiliza `Graphics.DrawLine`, `DrawEllipse`, `FillEllipse`, `FillRegion`, `DrawBezier`, `DrawPolygon`, `FillPolygon`, ni transformaciones gráficas del framework. Los píxeles se calculan en `int[]`, se transfieren al bitmap con `LockBits` y se presentan con `DrawImage`. `CopyFromScreen` solo captura la interfaz durante las pruebas. Las fuentes, botones y tablas son controles normales de Windows Forms.

## Documentación y verificación

- `docs/ALGORITMOS.md`: fórmulas, pseudocódigo, complejidad, ventajas y limitaciones.
- `docs/RESULTADOS.md`: tablas de tiempos y píxeles, error radial, diferencias numéricas y análisis de resultados.
- `examples/circuito-demo.json`: circuito editable de ejemplo.

La verificación inicial se realizó con Mono 6.8: **368 185 comprobaciones matemáticas y de renderizado**, más **22 comprobaciones de interacción** en una pantalla virtual Xvfb. La solución también compila con el `xbuild` disponible, que emite una advertencia por la antigüedad de su toolset frente a .NET Framework 4.7.2. Se comprobó el código compilado contra las referencias 4.7.2; la ejecución nativa en Windows queda pendiente de realizar en ese sistema.

Límites deliberados: hasta 32 controles (Bézier de grado 31), 500 primitivas, 100 vértices por polígono, JSON de hasta 2 MB y 5000 intervalos en el laboratorio Bézier. El editor usa 600 intervalos para curvas. Las B-Splines son uniformes y sujetas en los extremos, de grado máximo 3. El cierre añadido es recto, sin prometer continuidad de tangente. La perspectiva es una demostración básica sobre un plano: no incluye colisiones, física del automóvil ni un editor volumétrico.
