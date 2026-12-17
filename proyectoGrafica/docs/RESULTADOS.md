# Resultados experimentales

Mediciones reales de esta implementación. Entorno: Unix 7.1.5.76070105; CLR 4.0.30319.42000; proceso de 64 bits; Mono=True.

Cada fila usa 10 ejecuciones medidas y un calentamiento previo. Stopwatch.Frequency = 10000000 Hz. Se excluyen dibujo, copia de lienzos, preparación de parámetros y cálculo de diferencias. Se incluyen las listas y estructuras de trabajo del algoritmo. Los tiempos dependen del equipo, del JIT y del recolector de basura; no son garantías de rendimiento.

## Circunferencias

Centro (380, 300), tres radios. Píxeles únicos antes de recortar al lienzo; error radial = máximo |distancia al centro − radio|.

| Radio | Método | Iteraciones | Píxeles | Error radial px | Media ms | Mín. ms | Máx. ms |
|---:|---|---:|---:|---:|---:|---:|---:|
| 20 | Midpoint | 15 | 112 | 0.396078 | 0.009230 | 0.005600 | 0.031300 |
| 20 | Bresenham | 15 | 112 | 0.396078 | 0.006650 | 0.005500 | 0.008500 |
| 20 | Parametric | 126 | 120 | 0.591260 | 0.017430 | 0.015700 | 0.019000 |
| 80 | Midpoint | 57 | 452 | 0.488994 | 0.027710 | 0.023800 | 0.041200 |
| 80 | Bresenham | 57 | 452 | 0.488994 | 0.024630 | 0.023800 | 0.025800 |
| 80 | Parametric | 503 | 474 | 0.659779 | 0.078850 | 0.071100 | 0.089800 |
| 200 | Midpoint | 142 | 1132 | 0.489401 | 0.069830 | 0.062500 | 0.087900 |
| 200 | Bresenham | 142 | 1132 | 0.489401 | 0.072350 | 0.063100 | 0.090300 |
| 200 | Parametric | 1257 | 1202 | 0.663898 | 0.208740 | 0.191800 | 0.241100 |

## Rellenos

Lienzo 760 × 600. Fondo 0, borde 1, relleno 2. La columna Igual verifica la igualdad exacta de la imagen con FloodFill en cada escenario. La iteración de Scanline corresponde a una franja; en Flood y Boundary corresponde a un píxel extraído de la pila.

| Escenario / semilla | Método | Píxeles | Iteraciones | Igual | Media ms | Mín. ms | Máx. ms |
|---|---|---:|---:|---|---:|---:|---:|
| Rectángulo / (380,300) | Flood | 215061 | 215061 | Sí | 11.021250 | 10.201700 | 11.882100 |
| Rectángulo / (380,300) | Boundary | 215061 | 215061 | Sí | 11.753860 | 11.122300 | 12.277700 |
| Rectángulo / (380,300) | Scanline | 215061 | 399 | Sí | 5.292380 | 5.067200 | 5.528200 |
| Cóncavo / (380,300) | Flood | 144911 | 144911 | Sí | 7.194690 | 6.687800 | 7.673300 |
| Cóncavo / (380,300) | Boundary | 144911 | 144911 | Sí | 8.186330 | 7.710400 | 8.745900 |
| Cóncavo / (380,300) | Scanline | 144911 | 379 | Sí | 3.525350 | 3.337200 | 3.730500 |
| Anillo / (380,170) | Flood | 125724 | 125724 | Sí | 6.533070 | 5.998400 | 7.047700 |
| Anillo / (380,170) | Boundary | 125724 | 125724 | Sí | 7.174870 | 6.577000 | 7.669400 |
| Anillo / (380,170) | Scanline | 125724 | 620 | Sí | 3.041460 | 2.923100 | 3.120000 |

## Bézier

Puntos deterministas: Pᵢ = (50+800·i/n, 300+220·sin(1.7·i)). Se varían grado y muestras. Δ es la máxima distancia euclídea entre ambos resultados.

| Grado n | Muestras M+1 | Bernstein media ms | Casteljau media ms | Δ máxima px |
|---:|---:|---:|---:|---:|
| 3 | 101 | 0.022380 | 0.014110 | 1.271057E-013 |
| 3 | 1001 | 0.196720 | 0.131420 | 2.343714E-013 |
| 3 | 3001 | 0.620530 | 0.488500 | 2.343714E-013 |
| 10 | 101 | 0.050530 | 0.077730 | 2.343714E-013 |
| 10 | 1001 | 0.518230 | 0.767110 | 5.691443E-013 |
| 10 | 3001 | 1.617150 | 2.405060 | 5.691443E-013 |
| 25 | 101 | 0.122800 | 0.462300 | 4.687428E-013 |
| 25 | 1001 | 1.744940 | 4.556410 | 9.112693E-013 |
| 25 | 3001 | 3.643640 | 13.448580 | 1.255712E-012 |

## Interpretación

- Punto medio y Bresenham producen aquí el mismo contorno con diferentes parámetros de decisión. Sus iteraciones aprovechan ocho simetrías. Paramétrico recorre la vuelta completa con senos y cosenos, genera otro conjunto de píxeles y requiere más evaluaciones. El HashSet utilizado para eliminar duplicados también forma parte del coste medido.
- Los tres rellenos coinciden en estos lienzos de interior uniforme y borde cerrado. Scanline reduce las operaciones de pila al trabajar por franjas. Esto no implica que siempre sea más rápido: la geometría, la conectividad y las asignaciones de memoria influyen. BoundaryFill puede recorrer varios colores interiores; FloodFill y Scanline solo reemplazan el color inicial.
- En Bézier, la complejidad asintótica no determina por sí sola el ganador para grados pequeños: Bernstein emplea Math.Pow y Casteljau usa interpolaciones. Al aumentar n, el trabajo cuadrático de Casteljau crece más rápidamente. Las discrepancias observadas se deben a la aritmética double; estas pruebas no demuestran estabilidad para grados o escalas arbitrarios.
- Para explicar la construcción geométrica y para el simulador se usa De Casteljau. Para comparar evaluación directa en grados mayores se incluye Bernstein. Las B-Splines del editor se evalúan por De Boor y no se confunden con las curvas de Bézier de la comparación.
