# Plan de Implementación: Gestión de Pedidos, Familias de Material y Base para Taller (Estilo PrefGest)

## 1. Visión Estratégica y Valoración del Enfoque

Integrar **Familias de Material + Acabados + Catálogo técnico opcional** desde el arranque del módulo de Pedidos es una decisión de arquitectura muy acertada si a medio plazo se van a desarrollar módulos de:
1. **Presupuestación de ventanas y carpintería** (despiece automático por series y huecos).
2. **Fabricación en taller** (órdenes de fabricación y partes de corte).
3. **Optimización de corte de barras 1D** en tronzadora (longitudes comerciales, ancho de hoja de sierra, despunte y aprovechamiento de retales).
4. **Escandallo y corte de chapas 2D** en cizalla / guillotina (formatos comerciales, espesor, sentido de veta y retales).

Este planteamiento conecta directamente con los módulos ya operativos en **TareasObras v2** (`.NET 10`, `EF Core 10 + PostgreSQL`, `Angular 20`, `PrimeNG 20`, `Tailwind CSS 3.4`): **Proveedores**, **Numeración automática** (`Secuencias` / `ConfiguracionesNumeracion`), **Presupuestos por Partidas** e imputación de costes reales en **`MaterialObra`**.

### Regla de oro anti-bloqueo (lección clave de software tipo PrefGest)
* **Separar Artículo × Acabado:** un perfil (ej. *Marco 70mm COR-70*) o un accesorio (ej. *Manilla estándar*) se define **una sola vez** en el catálogo. El color/tratamiento (*RAL 7016 Texturado*, *Anodizado Plata*, *Bruto*, o *Bicolor ext/int*) es una dimensión independiente. Así se evita multiplicar las referencias por decenas de acabados.
* **Catálogo opcional desde el Día 1 (`ArticuloCatalogoId` nullable):** no es necesario cargar 3.000 referencias antes de hacer el primer pedido. Cualquier línea se puede crear indicando únicamente su **Familia** (para determinar qué campos físicos exige) y escribiendo la descripción libremente, con un botón rápido **"Guardar en catálogo"** para ir construyendo el maestro de forma orgánica.

```mermaid
flowchart LR
    P["Presupuesto Ventanas / Obra"] --> E["Escandallo y Despiece"]
    E --> O1["Optimizador 1D (Barras / Tronzadora)"]
    E --> O2["Optimizador 2D (Chapas / Cizalla)"]
    R[("Stock de Retales")] -.->|"Reutiliza sobrantes"| O1
    R -.->|"Reutiliza sobrantes"| O2
    O1 -->|"Faltante comercial"| PED["Pedidos a Proveedor"]
    O2 -->|"Faltante comercial"| PED
    P -.->|"Compra directa"| PED
    PED --> REC["Recepción / Albarán"]
    REC --> MO["MaterialObra (Coste Real Obra)"]
    REC --> R
```

---

## 2. Arquitectura de Maestros (Familias, Acabados y Catálogo Técnico)

### 2.1. `FamiliaMaterial : BaseEntity`
Define la clasificación del material y el **comportamiento del formulario, validaciones y cálculos**. Admite jerarquía de 2 niveles (`FamiliaPadreId` nullable) para organizar en el futuro familias generales y series (ej. *Perfilería Aluminio → Cortizo COR-70*).

| Propiedad | Tipo | Descripción |
| :--- | :--- | :--- |
| `Codigo` | `string (30)` | Código único corto (ej. `PERF-ALU`, `ACC-HER`, `VIDRIO`, `CHAPA-FE`) |
| `Nombre` | `string (100)` | Nombre visible de la familia |
| `Descripcion` | `string?` | Notas internas sobre la familia |
| `FamiliaPadreId` | `Guid?` | FK autorreferenciada opcional (ej. Serie dentro de Perfilería) |
| `TipoComportamiento` | `TipoLineaPedido` | Determina qué medidas y cálculos aplican (`Accesorio`, `Barra`, `Vidrio`, `Chapa`, `Otro`) |
| `MaterialDefecto` | `string? (80)` | Material preseleccionado (Aluminio, Hierro, PVC, Plástico, Inox…) |
| `UnidadDefecto` | `string (20)` | Ej. `ud`, `barra`, `pieza`, `chapa` |
| `UnidadPrecioDefecto` | `UnidadPrecioPedido` | Ej. `PorUnidad`, `PorMetroLineal`, `PorMetroCuadrado`, `PorKg` |
| `PermiteAcabado` | `bool` | Si habilita selector de acabado (ej. `false` en vidrios estándar, `true` en barras/accesorios/chapas) |
| `PermiteBicolor` | `bool` | Si permite acabado exterior + interior (perfiles RPT / PVC bicolor) |
| `EsOptimizableCorte` | `bool` | Marca si entrará en el futuro optimizador 1D (barras) o 2D (chapas) |
| `Activa` | `bool` | Activo/Inactivo para nuevos pedidos |
| `Orden` | `int` | Orden de visualización en selectores y hojas de pedido |

#### Seed inicial recomendado de Familias
| Código | Nombre | Comportamiento | Material defecto | Unidad | Unidad precio defecto | Acabado / Bicolor / Optimizable |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `ACC-HER` | Accesorios y Herrajes | `Accesorio` | — | `ud` | `PorUnidad` | Acabado: Sí · Bicolor: No · Opt: No |
| `PERF-ALU` | Perfilería Aluminio | `Barra` | Aluminio | `barra` | `PorMetroLineal` | Acabado: Sí · Bicolor: Sí · Opt: Sí |
| `PERF-FE` | Perfilería Hierro / Acero | `Barra` | Hierro | `barra` | `PorKg` | Acabado: Sí · Bicolor: No · Opt: Sí |
| `PERF-PVC` | Perfilería PVC | `Barra` | PVC | `barra` | `PorMetroLineal` | Acabado: Sí · Bicolor: Sí · Opt: Sí |
| `PERF-PLA` | Perfilería Plástico / Técnico | `Barra` | Plástico | `barra` | `PorMetroLineal` | Acabado: Sí · Bicolor: No · Opt: Sí |
| `VIDRIO` | Vidrios y Acristalamientos | `Vidrio` | Vidrio | `pieza` | `PorMetroCuadrado` | Acabado: No · Bicolor: No · Opt: No |
| `CHAPA-ALU` | Chapas de Aluminio | `Chapa` | Aluminio | `chapa` | `PorMetroCuadrado` | Acabado: Sí · Bicolor: No · Opt: Sí |
| `CHAPA-FE` | Chapas de Hierro / Acero | `Chapa` | Hierro | `chapa` | `PorKg` | Acabado: Sí · Bicolor: No · Opt: Sí |
| `CHAPA-INOX` | Chapas Acero Inoxidable | `Chapa` | Acero Inox | `chapa` | `PorKg` | Acabado: Sí · Bicolor: No · Opt: Sí |
| `CHAPA-COMP` | Paneles / Chapas Composite | `Chapa` | Composite | `chapa` | `PorMetroCuadrado` | Acabado: Sí · Bicolor: Sí · Opt: Sí |
| `CONSUM` | Consumibles y Varios | `Otro` | — | `ud` | `PorUnidad` | Acabado: No · Bicolor: No · Opt: No |

### 2.2. `Acabado : BaseEntity`
Catálogo maestro de acabados reutilizable entre pedidos, artículos, presupuestos y taller.

| Propiedad | Tipo | Descripción |
| :--- | :--- | :--- |
| `Codigo` | `string (40)` | Código único (ej. `BRUTO`, `ANOD-PLATA`, `RAL7016T`, `RAL9010B`, `FOL-ROBLE`) |
| `Nombre` | `string (120)` | Nombre legible (ej. `Lacado RAL 7016 Texturado`) |
| `Grupo` | `GrupoAcabado` | `Lacado`, `Anodizado`, `FoliadoPVC`, `Bruto`, `Galvanizado`, `Inox`, `Otro` |
| `ColorHex` | `string? (7)` | Color visual para badge/chip en UI y hojas de taller (ej. `#383E42`) |
| `IncrementoPorcentaje` | `decimal(5,2)?` | Recargo orientativo respecto a bruto/blanco para el futuro presupuestador |
| `Activo` | `bool` | Activo/Inactivo |

### 2.3. `ArticuloCatalogo : BaseEntity` *(Opcional en líneas hoy, base para escandallo y optimización mañana)*
Permite registrar artículos recurrentes sin obligar a darlos de alta previamente para poder pedir.

* **Datos comunes:**
  * `FamiliaMaterialId` (`Guid`, FK obligatoria)
  * `ProveedorHabitualId` (`Guid?`, FK nullable a `Proveedor`)
  * `Referencia` (`string (60)`)
  * `Descripcion` (`string (250)`)
  * `UnidadBase` (`string (20)`)
  * `UnidadPrecioDefecto` (`UnidadPrecioPedido`)
  * `PrecioCosteBase` (`decimal(10,2)?`)
  * `Activo` (`bool`)
* **Parámetros técnicos 1D (Barras / Perfiles):**
  * `LargoComercialMm` (`decimal(10,2)?` — ej. `6500`, `6000`, `5800`)
  * `PesoKgPorMetro` (`decimal(8,3)?` — para conversión `ml` ↔ `kg` en aluminio/hierro)
  * `DespunteMm` (`decimal(6,2)?` — pérdida de cabezas/mordaza en tronzadora, ej. `50 mm`)
  * `EsPerfilBicolor` (`bool`)
* **Parámetros técnicos 2D (Chapas / Cizalla):**
  * `AnchoComercialMm` (`decimal(10,2)?` — ej. `1000`, `1250`, `1500`)
  * `AltoComercialMm` (`decimal(10,2)?` — ej. `2000`, `2500`, `3000`)
  * `EspesorMm` (`decimal(8,2)?` — ej. `1.5`, `2.0`, `3.0`)
  * `PesoKgPorM2` (`decimal(8,3)?`)
  * `TieneSentidoVeta` (`bool` — impide rotación de 90° en el futuro nesting de cizalla/cepillados)
* **Parámetros técnicos Vidrio:**
  * `EspesorMm` (`decimal(8,2)?` — espesor total del conjunto, ej. `24 mm` para `4/16/4`)
  * `MinimoFacturableM2` (`decimal(6,3)?` — mínimo por pieza del proveedor, ej. `0.50` o `0.70 m²`)
* **Parámetros Accesorio:**
  * `UnidadesPorEnvase` (`int?` — cajas, bolsas, juegos)

---

## 3. Modelo de Pedidos (`Pedido` y `LineaPedido`)

### 3.1. Nuevos Enums (`TareasObras.Domain/Enums/`)
Crear `PedidosEnums.cs` y ampliar `TipoNumeracion.cs`:

```csharp
public enum TipoLineaPedido
{
    Accesorio = 1,
    Barra = 2,
    Vidrio = 3,
    Chapa = 4,
    Otro = 5
}

public enum EstadoPedido
{
    Borrador = 0,
    Enviado = 1,
    RecibidoParcial = 2,
    Recibido = 3,
    Cancelado = 4
}

public enum UnidadPrecioPedido
{
    PorUnidad = 1,
    PorMetroLineal = 2,
    PorMetroCuadrado = 3,
    PorKg = 4
}

public enum OrigenPedido
{
    Manual = 0,
    DesdePresupuesto = 1,
    DesdeTallerOptimizacion = 2,
    ReposicionStock = 3
}

public enum GrupoAcabado
{
    Lacado = 1,
    Anodizado = 2,
    FoliadoPVC = 3,
    Bruto = 4,
    Galvanizado = 5,
    Inox = 6,
    Otro = 99
}

public enum TipoOrigenAdjunto
{
    ArchivoDefinido = 1,
    ManoAlzadaIA = 2,
    EditorVectorial = 3
}
```

Y en `TipoNumeracion.cs`:
```csharp
public enum TipoNumeracion
{
    Obra = 1,
    Presupuesto = 2,
    Tarea = 3,
    Pedido = 4   // Seed ConfiguracionNumeracion: "PED-{yyyy}-{n}", Relleno = 4, ReinicioAnual = true
}
```

### 3.2. Entidad `Pedido : BaseEntity`
| Propiedad | Tipo | Notas |
| :--- | :--- | :--- |
| `Numero` | `string (40)` | Único, generado con `TipoNumeracion.Pedido` (`PED-2026-0001`) |
| `ObraId` | `Guid?` | **Nullable** para permitir pedidos de stock/taller sin obra asociada |
| `ProveedorId` | `Guid?` | Nullable en `Borrador`; **obligatorio** al pasar a `Enviado` |
| `Estado` | `EstadoPedido` | `Borrador` por defecto |
| `Origen` | `OrigenPedido` | `Manual` por defecto (`DesdePresupuesto`, `DesdeTallerOptimizacion`, `ReposicionStock`) |
| `FechaPedido` | `DateTime` | Fecha de emisión/creación |
| `FechaEntregaPrevista` | `DateTime?` | Para detectar pedidos retrasados en KPIs |
| `FechaRecepcion` | `DateTime?` | Se asigna automáticamente al completar la recepción |
| `DireccionEntrega` | `string? (300)` | Por defecto sugiere dirección de la Obra o del Taller |
| `ReferenciaProveedor` | `string? (80)` | Nº de confirmación / presupuesto del proveedor |
| `Observaciones` | `string?` | Instrucciones de entrega, horario, descarga |
| `Lineas` | `ICollection<LineaPedido>` | Líneas del pedido ordenadas por `Orden` |

**Propiedades calculadas (`[NotMapped]`):**
* `TotalEstimado` → `Lineas.Where(l => !l.IsDeleted).Sum(l => l.ImporteEstimado ?? 0)`
* `CantidadTotalPedida` / `CantidadTotalRecibida` → cálculo de `PorcentajeRecepcion`
* `TienePendientes` → `Lineas.Any(l => !l.IsDeleted && l.CantidadRecibida < l.Cantidad)`

### 3.3. Entidad `LineaPedido : BaseEntity`
Tabla única con discriminador `Tipo` (`TipoLineaPedido`) y columnas físicas tipadas en **milímetros (`mm`)**.

| Propiedad | Tipo | Notas |
| :--- | :--- | :--- |
| `PedidoId` | `Guid` | FK a `Pedido` (`OnDelete(Cascade)`) |
| `Orden` | `int` | Orden de línea dentro del pedido |
| `FamiliaMaterialId` | `Guid` | FK a `FamiliaMaterial` (`OnDelete(Restrict)`) |
| `Tipo` | `TipoLineaPedido` | Copiado/derivado de la familia para consultas rápidas |
| `ArticuloCatalogoId` | `Guid?` | FK nullable a `ArticuloCatalogo` (`OnDelete(SetNull)`) |
| `Referencia` | `string? (80)` | Código del perfil, accesorio, composición o chapa |
| `Descripcion` | `string (300)` | Descripción clara para proveedor y taller |
| `Material` | `string? (80)` | Aluminio, Hierro, PVC, Plástico, Inox… |
| `AcabadoId` | `Guid?` | FK nullable a `Acabado` |
| `AcabadoTexto` | `string? (120)` | Snapshot legible o acabado manual libre |
| `AcabadoInteriorId` | `Guid?` | FK nullable a `Acabado` (perfiles bicolor) |
| `AcabadoInteriorTexto` | `string? (120)` | Snapshot legible interior si es bicolor |
| `Cantidad` | `decimal(12,3)` | Unidades / barras / piezas / chapas pedidas |
| `CantidadRecibida` | `decimal(12,3)` | Acumulado recibido (soporta entregas parciales) |
| `Unidad` | `string (20)` | `ud`, `barra`, `pieza`, `chapa`, `ml`, `m²` |
| `LargoMm` | `decimal(10,2)?` | Largo de barra en mm (ej. `6500`) |
| `AnchoMm` | `decimal(10,2)?` | Ancho de vidrio o chapa en mm (ej. `1200`) |
| `AltoMm` | `decimal(10,2)?` | Alto/largo de vidrio o chapa en mm (ej. `2100`) |
| `EspesorMm` | `decimal(8,2)?` | Espesor en mm (obligatorio en chapas, opcional en vidrio/barra) |
| `PesoUnitarioKg` | `decimal(10,3)?` | Opcional, útil para perfiles/chapas facturadas por kg |
| `PesoTotalKg` | `decimal(12,3)?` | `PesoUnitarioKg * Cantidad` o calculado desde `ml * PesoKgPorMetro` |
| `PrecioUnitario` | `decimal(10,2)?` | Opcional (puede pedirse sin precio cerrado) |
| `UnidadPrecio` | `UnidadPrecioPedido` | `PorUnidad`, `PorMetroLineal`, `PorMetroCuadrado`, `PorKg` |
| `LineaPartidaId` | `Guid?` | FK nullable a `LineaPartida` del presupuesto de la obra |
| `TieneFormaEspecial` | `bool` | Marca visual `[FORMA]` en líneas de vidrio/chapa con croquis o geometría no rectangular |
| `FormaTipo` | `string? (60)` | Clasificación opcional (`Trapecio`, `Triángulo`, `Chaflán`, `Escote`, `Arco`, `PlegadoChapa`, `Polígono`, `DXF`) |
| `Observaciones` | `string? (500)` | Plegados de chapa, cantos pulidos, palillaje, corte a medida, etc. |
| `Adjuntos` | `ICollection<AdjuntoLineaPedido>` | Planos DXF/PDF/imagen o croquis vectoriales limpios asociados a la línea |

**Propiedades calculadas (`[NotMapped]`):**
* `MetrosLinealesTotales`: `Tipo == Barra && LargoMm.HasValue ? Math.Round(Cantidad * (LargoMm.Value / 1000m), 3) : null`
* `MetrosCuadradosUnitarios`: `(Tipo == Vidrio || Tipo == Chapa) && AnchoMm.HasValue && AltoMm.HasValue ? Math.Round((AnchoMm.Value / 1000m) * (AltoMm.Value / 1000m), 4) : null`
* `MetrosCuadradosTotales`: `MetrosCuadradosUnitarios.HasValue ? Math.Round(MetrosCuadradosUnitarios.Value * Cantidad, 3) : null`
* `ImporteEstimado`: evalúa `PrecioUnitario` según `UnidadPrecio`:
  * `PorUnidad` → `Cantidad * PrecioUnitario`
  * `PorMetroLineal` → `(MetrosLinealesTotales ?? Cantidad) * PrecioUnitario`
  * `PorMetroCuadrado` → `(MetrosCuadradosTotales ?? Cantidad) * PrecioUnitario`
  * `PorKg` → `(PesoTotalKg ?? (PesoUnitarioKg * Cantidad) ?? 0) * PrecioUnitario`

### 3.4. Matriz de Validación y Campos por Tipo de Línea

| Campo | Accesorio | Barra / Perfil | Vidrio | Chapa / Panel | Otro |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `FamiliaMaterialId` | **Obligatorio** | **Obligatorio** | **Obligatorio** | **Obligatorio** | **Obligatorio** |
| `Referencia` | Opcional | Recomendado | Opcional | Opcional | Opcional |
| `Descripcion` | **Obligatorio** | **Obligatorio** | **Obligatorio** *(ej. 4/16/4 BE)* | **Obligatorio** | **Obligatorio** |
| `Cantidad` | **Obligatorio (>0)** | **Obligatorio (>0)** | **Obligatorio (>0)** | **Obligatorio (>0)** | **Obligatorio (>0)** |
| `Material` | — | **Obligatorio** | — | **Obligatorio** | — |
| `Acabado` (+ `Interior` si bicolor) | Recomendado | Recomendado | — | Recomendado | — |
| `LargoMm` | — | **Obligatorio (>0)** | — | — | — |
| `AnchoMm` × `AltoMm` | — | — | **Obligatorio (>0)** | **Obligatorio (>0)** | — |
| `EspesorMm` | — | Opcional | Opcional | **Obligatorio (>0)** | — |
| **Cálculo automático** | — | `ml` totales | `m²` ud y totales | `m²` ud y totales | — |

### 3.5. Formas Especiales y Croquis Técnicos (`AdjuntoLineaPedido : BaseEntity`)
Para soportar **vidrios y chapas con formas especiales** (trapecios, escotes, chaflanes, arcos, chapas plegadas) sin distorsionar medidas reales, se añade una entidad hija `1..N` por `LineaPedido` que reutiliza `LocalFileStorageService` y el cliente de **Gemini Visión** ya existentes en el proyecto.

#### Modelo `AdjuntoLineaPedido : BaseEntity`
| Propiedad | Tipo | Notas |
| :--- | :--- | :--- |
| `LineaPedidoId` | `Guid` | FK a `LineaPedido` (`OnDelete(Cascade)`) |
| `TipoOrigen` | `TipoOrigenAdjunto` | `ArchivoDefinido = 1`, `ManoAlzadaIA = 2`, `EditorVectorial = 3` |
| `NombreArchivoOriginal` | `string (255)` | Nombre original del fichero subido o generado |
| `MimeType` | `string (100)` | `application/dxf`, `image/jpeg`, `image/png`, `application/pdf`, `image/svg+xml` |
| `ArchivoOriginalUrl` | `string? (500)` | Fichero original intacto (`DXF`, `JPG`, `PNG`, `PDF` o foto del croquis) |
| `GeometriaJson` | `string? (jsonb)` | Geometría estructurada en PostgreSQL (`jsonb`): vértices `(x,y)` en `mm`, segmentos rectos/arcos, cotas, ángulos, taladros, desarrollo de plegado |
| `SvgLimpio` | `string?` | SVG vectorial limpio a líneas rectas con cotas (para UI e impresión en Hoja de Pedido) |
| `ReferenciaCara` | `string? (100)` | **Obligatorio en formas:** ej. `Vista desde Exterior`, `Vista desde Interior`, `Cara vista / lacada exterior` *(evita piezas fabricadas en espejo)* |
| `Observaciones` | `string? (500)` | Notas de fabricación/corte del croquis |

#### Estrategia en 3 vías unificadas
1. **Archivo bien definido (`DXF`, `JPG`, `PNG`, `PDF`) → Se mantiene intacto:**
   * Se conserva el archivo original descargable sin pasar por IA.
   * Si es `.dxf` (texto plano), el parser extrae entidades (`LINE`, `LWPOLYLINE`, `ARC`) para renderizar una **previsualización SVG limpia** y proponer automáticamente el rectángulo envolvente (`AnchoMm × AltoMm`).
2. **Croquis a mano alzada (foto de papel/boceto) → IA a vector limpio (*Human-in-the-Loop*):**
   * **Nunca** se genera una imagen nueva por píxeles (deformaría ángulos y cotas).
   * Gemini Visión devuelve JSON estructurado con `TipoForma`, vértices en `mm`, segmentos, cotas leídas y avisos de cierre/legibilidad.
   * El frontend dibuja un **SVG limpio a líneas rectas editable** (para ajustar cualquier cota/vértice antes de guardar), guarda tanto la foto original como el vector limpio, y permite **exportar a `.dxf`**.
3. **Plantillas paramétricas rápidas y editor recto:**
   * Vidrios: *Trapecio*, *Triángulo*, *Chaflán*, *Escote en esquina*, *Medio punto* y lienzo punto-a-punto con imán `90°/45°`.
   * Chapas plegadas: definición de tramos y ángulos (`30 mm → 90° → 150 mm → 90° → 40 mm`) con cálculo automático del **desarrollo total en `mm`** para cizalla.

### 3.6. Trazabilidad con Costes Reales (`MaterialObra`)
En `TareasObras.Domain/Entities/Presupuesto.cs` (`MaterialObra`):
* Añadir `public Guid? LineaPedidoId { get; private set; }` + navegación `public LineaPedido? LineaPedido { get; private set; }` (`OnDelete(SetNull)`).
* Permite que al recibir un pedido e imputar el material a la obra quede enlazado con su línea de pedido de origen y se evite imputar dos veces el mismo albarán o factura.

---

## 4. Diseño de Backend (`.NET 10` / Clean Architecture + CQRS + PostgreSQL)

Siguiendo estrictamente la estructura existente del proyecto:

### 4.1. `TareasObras.Domain`
* `Enums/PedidosEnums.cs` (`TipoLineaPedido`, `EstadoPedido`, `UnidadPrecioPedido`, `OrigenPedido`, `GrupoAcabado`, `TipoOrigenAdjunto`).
* `Enums/TipoNumeracion.cs` (añadir `Pedido = 4`).
* `Entities/FamiliaMaterial.cs` (con factory methods `Create`, `Update`, `Desactivar`).
* `Entities/Acabado.cs` (con factory methods `Create`, `Update`).
* `Entities/ArticuloCatalogo.cs` (con factory methods `Create`, `Update` y métodos específicos para parámetros 1D/2D).
* `Entities/Pedido.cs` (`Pedido` + `LineaPedido` + `AdjuntoLineaPedido` con métodos de dominio: `AgregarLinea`, `ActualizarLinea`, `EliminarLinea`, `CambiarEstado`, `RegistrarRecepcion`, `Cancelar`, `AgregarAdjunto`, `EliminarAdjunto`).
* `Entities/Presupuesto.cs` (añadir `LineaPedidoId` en `MaterialObra`).

### 4.2. `TareasObras.Application`
* `Common/Interfaces/IRepositories.cs`:
  * `IFamiliaMaterialRepository`
  * `IAcabadoRepository`
  * `IArticuloCatalogoRepository`
  * `IPedidoRepository`
  * Añadir las 4 propiedades en `IUnitOfWork`.
* `Features/FamiliasMaterial/` (CRUD + árbol/listado activo).
* `Features/Acabados/` (CRUD + filtro por grupo/búsqueda).
* `Features/Catalogo/` (CRUD de `ArticuloCatalogo` + búsqueda rápida por familia/referencia/descripción).
* `Features/Pedidos/`:
  * `DTOs/PedidoDtos.cs`: `PedidoListDto`, `PedidoDetailDto`, `LineaPedidoDto`, `CreatePedidoDto`, `SaveLineaPedidoDto`, `RecepcionPedidoDto`, `SugerenciasPedidoDto`.
  * `Queries/`: `GetPedidosQuery` (filtros por `obraId`, `proveedorId`, `estado`, `soloPendientes`, `search`), `GetPedidoByIdQuery`, `GetPedidosByObraQuery`, `GetSugerenciasPedidosQuery`.
  * `Commands/`: `CreatePedidoCommand`, `UpdatePedidoCommand`, `DeletePedidoCommand`, `CambiarEstadoPedidoCommand`, `AddLineaPedidoCommand`, `UpdateLineaPedidoCommand`, `DeleteLineaPedidoCommand`, `DuplicarLineaPedidoCommand`, `RegistrarRecepcionPedidoCommand`, `CrearArticuloDesdeLineaCommand`.
  * `Validators/`: reglas FluentValidation dependientes de `TipoLineaPedido` (p. ej. exigir `LargoMm > 0` si `Barra`, `AnchoMm > 0 && AltoMm > 0` si `Vidrio` o `Chapa`, `EspesorMm > 0` si `Chapa`, `ProveedorId != null` al pasar de `Borrador` a `Enviado`).

### 4.3. `TareasObras.Infrastructure`
* `Persistence/AppDbContext.cs`:
  * `DbSet<FamiliaMaterial>`, `DbSet<Acabado>`, `DbSet<ArticuloCatalogo>`, `DbSet<Pedido>`, `DbSet<LineaPedido>`, `DbSet<AdjuntoLineaPedido>`.
  * Filtros globales de soft delete (`HasQueryFilter(e => !e.IsDeleted)`).
  * Precisiones decimales explícitas (`(12,3)` cantidades, `(10,2)` medidas mm y precios, `(8,2)` espesor, `(8,3)` pesos por metro/m²) y columna `GeometriaJson` mapeada como `jsonb` en PostgreSQL.
  * Índices únicos en `Pedido.Numero`, `FamiliaMaterial.Codigo`, `Acabado.Codigo`, y compuesto `(FamiliaMaterialId, Referencia)` en `ArticuloCatalogo` (cuando `Referencia` no sea nula y `!IsDeleted`).
  * Seed en `ConfiguracionNumeracion` para `TipoNumeracion.Pedido` (`PED-{yyyy}-{n}`).
  * Seed inicial de `FamiliaMaterial` y `Acabado` básicos (Bruto, Blanco RAL 9010, Gris Antracita RAL 7016, Negro RAL 9005, Anodizado Plata, Inox Satinado).
* `Persistence/Repositories/Repositories.cs`: implementar repositorios + actualizar `UnitOfWork`.
* Servicios de infraestructura para formas:
  * Reutilizar `LocalFileStorageService` bajo `/uploads/pedidos/{año}/{mes}/`.
  * `IDxfParserService` (Fase 1): lee entidades `LINE`/`LWPOLYLINE`/`ARC` de archivos `.dxf` para extraer preview SVG y `AnchoMm × AltoMm`.
  * `ICroquisIaService` (Fase 2): reutiliza el patrón de Gemini Visión para vectorizar croquis a mano alzada a `GeometriaJson` + exportador `.dxf`.
* Migración EF Core (PostgreSQL / `Npgsql`):
  ```bash
  dotnet ef migrations add AddPedidosYCatalogoFamilias --project src/TareasObras.Infrastructure --startup-project src/TareasObras.API
  dotnet ef database update --project src/TareasObras.Infrastructure --startup-project src/TareasObras.API
  ```

### 4.4. `TareasObras.API`
Políticas de autorización confirmadas:
* **Lectura (`GET`):** `[Authorize]` (todos los roles autenticados).
* **Operarios (`Operario`):** pueden crear pedidos en estado **`Borrador`** (`POST /api/pedidos`) y gestionar líneas/adjuntos únicamente en **sus propios borradores** (`CreatedBy == currentUser && Estado == Borrador`). No pueden cambiar estado a `Enviado`, recepcionar ni borrar pedidos enviados.
* **Admin / Supervisor:** gestión completa (aprobar/enviar, editar cualquier pedido, recepcionar, imputar a obra, gestionar maestros de Familias/Acabados/Catálogo).

Controladores:
* **`FamiliasMaterialController`** (`/api/familias-material`): `GET`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}`
* **`AcabadosController`** (`/api/acabados`): `GET`, `POST`, `PUT /{id}`, `DELETE /{id}`
* **`CatalogoArticulosController`** (`/api/catalogo-articulos`): `GET` (paginado/filtrado por familia y búsqueda), `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}`
* **`PedidosController`** (`/api/pedidos`):
  * `GET /api/pedidos` · `GET /api/pedidos/{id}` · `GET /api/pedidos/obra/{obraId}`
  * `POST /api/pedidos` *(Admin, Supervisor, Operario — Operario solo `Borrador`)*
  * `PUT /api/pedidos/{id}` · `DELETE /api/pedidos/{id}`
  * `PATCH /api/pedidos/{id}/estado` *(Admin, Supervisor)*
  * `POST /api/pedidos/{id}/lineas` · `PUT /api/pedidos/{id}/lineas/{lineaId}` · `DELETE /api/pedidos/{id}/lineas/{lineaId}` · `POST /api/pedidos/{id}/lineas/{lineaId}/duplicar`
  * `POST /api/pedidos/{id}/lineas/{lineaId}/adjuntos` · `GET /api/pedidos/{id}/lineas/{lineaId}/adjuntos/{adjuntoId}/archivo` · `DELETE /api/pedidos/{id}/lineas/{lineaId}/adjuntos/{adjuntoId}`
  * `POST /api/pedidos/{id}/lineas/{lineaId}/adjuntos/analizar-croquis-ia` *(Fase 2)* · `GET /api/pedidos/{id}/lineas/{lineaId}/adjuntos/{adjuntoId}/exportar-dxf` *(Fase 2)*
  * `POST /api/pedidos/{id}/lineas/{lineaId}/guardar-catalogo`
  * `POST /api/pedidos/{id}/recepcion` *(Admin, Supervisor)*

---

## 5. Diseño de Frontend (`Angular 20` + `PrimeNG 20` + `Tailwind CSS`)

### 5.1. Rutas y Navegación
* En `app.routes.ts`:
  * `/pedidos` → `PedidosListComponent`
  * `/pedidos/:id` → `PedidoDetailComponent` (editor + vista de impresión)
  * `/catalogo` → `CatalogoMaestroComponent` (tabs: *Familias*, *Acabados*, *Artículos*)
* En `shell.component.ts`:
  * Añadir en grupo **Recursos & Logística** (`navGroups`): `Pedidos` (`pi-shopping-cart`, `/pedidos`) y `Catálogo Taller` (`pi-tags`, `/catalogo`, roles `Admin, Supervisor`).
  * Añadir entradas en `allOmniboxItems` (`Ctrl + K`) para acceso instantáneo.
* En `obra-detail.component.html`:
  * Añadir pestaña `<p-tab value="pedidos">Pedidos</p-tab>` junto a *Información*, *Presupuesto*, *Mano de Obra* y *Materiales*, filtrada a esa obra y con botón **"Nuevo pedido para esta obra"**.

### 5.2. Pantallas y UX clave
1. **Listado Global de Pedidos (`/pedidos`):**
   * Tarjetas KPI: *Borradores*, *Enviados / En tránsito*, *Recepción parcial*, *Retrasados* (`FechaEntregaPrevista < hoy` y no recibido).
   * Filtros por Obra (incluyendo opción *"Stock / Taller"*), Proveedor, Estado y búsqueda por número/referencia.
2. **Editor de Pedido (`/pedidos/:id` o modal de alta rápida):**
   * Cabecera: Nº Pedido (autogenerado), Obra (opcional), Proveedor (obligatorio para enviar), Fecha pedido, Fecha prevista, Dirección de entrega, Observaciones.
   * **Selector visual de Familia / Tipo de línea:** botones/pills rápidos por familia (*Accesorio*, *Barra*, *Vidrio*, *Chapa*, *Otro*) que adaptan al instante los campos visibles del formulario:
     * **Accesorio:** Buscador catálogo (opcional) + Ref + Descripción + Uds + Acabado + Precio (`€/ud`).
     * **Barra:** Familia/Material (*Aluminio, Hierro, PVC, Plástico…*) + Ref + Descripción + Uds + Largo en `mm` (con chips de presets rápidos `3000`, `5800`, `6000`, `6500 mm`) + Acabado (+ Acabado interior si `PermiteBicolor`) → muestra en vivo `Total: XX,XX ml` (y `kg` si hay peso/m).
     * **Vidrio:** Descripción/Composición + Uds + `Ancho (mm)` × `Alto (mm)` + Espesor opcional + Notas de manufactura (templado, canto pulido, palillaje) → muestra en vivo `X,XX m²/ud · Total: XX,XX m²`.
     * **Chapa:** Familia/Material + Espesor (`mm`) + `Ancho (mm)` × `Alto (mm)` + Uds + Acabado + Notas (plegados/corte cizalla) → muestra en vivo `Total: XX,XX m²`.
   * Acciones por línea: **Duplicar línea** (imprescindible para meter 10 medidas seguidas del mismo vidrio o el mismo perfil en varios acabados), reordenar y **"Guardar en catálogo"**.
3. **Modal de Recepción de Material:**
   * Muestra cada línea con `Pedido | Ya recibido | Recibir ahora` + botón **"Recibir todo pendiente"** en 1 clic.
   * Campos de albarán: `NumeroAlbaran`, `FechaRecepcion`.
   * Checkbox **"Imputar coste a Materiales de la Obra"** (marcado por defecto cuando el pedido tiene `ObraId` y la línea tiene precio o se introduce precio de albarán; desmarcable si la factura se imputará después vía escáner IA).
4. **Hoja de Pedido para Proveedor:**
   * Vista imprimible / PDF del navegador limpia con cabecera de empresa/obra, dirección de entrega y tabla **agrupada por Familia/Tipo** (*Barras*, *Vidrios*, *Chapas*, *Accesorios*) con subtotales de `uds`, `ml`, `m²` y `kg`.
   * Botón **"Copiar texto para WhatsApp / Email"** con formato claro listo para pegar.

---

## 6. Roadmap de Integración con los Futuros Módulos de Taller

Gracias a diseñar hoy `FamiliaMaterial`, `Acabado`, `ArticuloCatalogo` (con parámetros 1D/2D), medidas en `mm` y `OrigenPedido`, la conexión futura no requerirá rehacer pedidos:

| Módulo futuro | Cómo enlaza con el diseño actual |
| :--- | :--- |
| **1. Presupuestador de Ventanas (tipo PrefGest)** | Se añadirán `ModeloVentana` y `ReglaEscandallo` apuntando a `ArticuloCatalogoId` + `AcabadoId` (ext/int) y fórmulas dimensionales (`Ancho - X`, `Alto - Y`). Al aprobar la ventana, genera directamente el despiece de barras, vidrios, chapas y accesorios. |
| **2. Optimizador de Corte de Barras (1D — Tronzadora)** | Agrupa las piezas del despiece por `(ArticuloCatalogoId, AcabadoId, AcabadoInteriorId)`, consulta retales reutilizables y optimiza el corte usando `LargoComercialMm`, `DespunteMm` y ancho de sierra (`kerf`, ej. `4-5 mm`). Las barras comerciales necesarias se convierten automáticamente en un `Pedido` (`Origen = DesdeTallerOptimizacion`) agrupado por proveedor habitual. |
| **3. Escandallo y Corte de Chapas en Cizalla (2D — Guillotina)** | Agrupa piezas por `(ArticuloCatalogoId / Material + EspesorMm + AcabadoId)`, ejecuta nesting guillotina 2D respetando `AnchoComercialMm × AltoComercialMm` y `TieneSentidoVeta`, emite la hoja de cortes para cizalla y genera el `Pedido` de las planchas comerciales faltantes. |
| **4. Gestión de Almacén y Retales** | Cuando una orden de corte termina, los sobrantes útiles (ej. barra `>= 800 mm` o chapa `>= 300×300 mm`) se guardan en una futura tabla `StockRetal` vinculada a `(ArticuloCatalogoId, AcabadoId)` para priorizarlos antes de comprar material nuevo. |

---

## 7. Plan de Ejecución por Fases

### Fase 1 — Núcleo de Pedidos + Maestros Base + Adjuntos de Forma Definidos (MVP Operativo)
* **Backend:**
  * Enums (`PedidosEnums.cs` incluyendo `TipoOrigenAdjunto`), entidades (`FamiliaMaterial`, `Acabado`, `ArticuloCatalogo`, `Pedido`, `LineaPedido`, `AdjuntoLineaPedido`), extensión `MaterialObra.LineaPedidoId` y `TipoNumeracion.Pedido`.
  * Migración PostgreSQL + seed de familias y acabados iniciales + `ConfiguracionNumeracion` para `Pedido`.
  * Repositorios, `UnitOfWork`, CQRS Handlers y Validators (incluyendo reglas de `Operario` en `Borrador` y soporte bicolor).
  * Servicio `IDxfParserService` + endpoints de adjuntos de forma (`DXF`, `JPG`, `PNG`, `PDF`) con preview SVG y extracción de `AnchoMm × AltoMm` en `.dxf`.
  * Controladores `FamiliasMaterialController`, `AcabadosController` y `PedidosController`.
* **Frontend:**
  * Modelos y servicios Angular (`pedidos.service.ts`, `familias-material.service.ts`, `acabados.service.ts`).
  * Listado global `/pedidos`, pestaña `Pedidos` en `ObraDetailComponent` y Editor de Pedido con formulario dinámico por tipo/familia, soporte bicolor, cálculo en vivo (`ml`, `m²`, importe), duplicado de líneas y adjuntar/previsualizar formas (`DXF`/`JPG`/`PNG`/`PDF` + `ReferenciaCara`).

### Fase 2 — Recepción, Costes Reales, Hoja de Pedido con Anexo de Croquis e IA Mano Alzada
* **Backend:**
  * `RegistrarRecepcionPedidoCommand` (recepción parcial/total + creación automática opcional en `MaterialObra` enlazada por `LineaPedidoId`) y cambio de estados con validaciones.
  * `ICroquisIaService` (Gemini Visión → `GeometriaJson` vectorial → SVG limpio a líneas rectas) + exportación a `.dxf`.
* **Frontend:**
  * Modal de recepción parcial/total con imputación a obra.
  * Botón **"Limpiar croquis a mano alzada con IA"** con editor interactivo de cotas/vértices sobre SVG recto y descarga `.dxf`.
  * Vista de impresión / PDF agrupada por familia con **Anexo de Croquis** automático (dibujos limpios, `ReferenciaCara`, medidas envolventes) y botón *"Copiar para WhatsApp / Email"*.
  * Pantalla de administración de **Familias** y **Acabados** (con selector de color hex) en `/catalogo`.

### Fase 3 — Catálogo Técnico Completo, Plantillas Paramétricas y Conexión con Presupuestos / IA
* **Frontend + Backend:**
  * Pestaña completa de **Artículos de Catálogo** en `/catalogo` con parámetros 1D (`LargoComercialMm`, `PesoKgPorMetro`, `DespunteMm`) y 2D (`AnchoComercialMm`, `AltoComercialMm`, `EspesorMm`, `TieneSentidoVeta`).
  * Autocompletado de artículos al crear líneas + acción **"Guardar línea en catálogo"**.
  * **Plantillas paramétricas rápidas** para vidrios (*Trapecio*, *Triángulo*, *Chaflán*, *Escote*, *Medio punto*) y **chapas plegadas** con cálculo automático del desarrollo para cizalla.
  * Generación asistida de Pedido desde líneas de material de un `Presupuesto` aprobado.
  * Vinculación opcional de albaranes/facturas escaneadas con IA contra pedidos pendientes de recibir.

### Fase 4 — Módulos de Taller (Presupuestador + Optimizadores 1D / 2D + Retales)
* Presupuestador modular de ventanas/cerramientos con reglas de escandallo.
* Motor de optimización de corte de barras 1D (tronzadora) → generación automática de `Pedido`.
* Motor de escandallo y guillotina 2D para chapas (cizalla) → generación automática de `Pedido`.
* Inventario de barras/chapas y retales reutilizables.

---

## 8. Decisiones Confirmadas ✅

1. **Formas especiales en vidrios y chapas:** Aprobado el enfoque en 3 vías con `AdjuntoLineaPedido` y `ReferenciaCara` (Fase 1: adjuntos definidos `DXF`/`JPG`/`PNG`/`PDF` + preview SVG/bounding box de DXF; Fase 2: IA mano alzada a vector limpio + export DXF + Anexo de Croquis; Fase 3: plantillas paramétricas y desarrollo de plegado).
2. **Unidades en milímetros (`mm`):** Confirmado. Todas las medidas (`LargoMm`, `AnchoMm`, `AltoMm`, `EspesorMm`) se almacenan en `mm`, mostrando la conversión visual a `ml` y `m²`.
3. **Soporte Bicolor (Exterior / Interior):** Confirmado desde Fase 1 (`AcabadoId`/`AcabadoTexto` + `AcabadoInteriorId`/`AcabadoInteriorTexto`).
4. **`ObraId` opcional:** Confirmado. Se permiten pedidos de stock/taller sin obra asociada.
5. **Permisos de `Operario`:** Confirmado. Los operarios pueden crear pedidos en estado `Borrador` (y editar líneas/adjuntos de sus propios borradores); `Admin` y `Supervisor` revisan, envían y recepcionan.
