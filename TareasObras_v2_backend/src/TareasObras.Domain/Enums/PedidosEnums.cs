namespace TareasObras.Domain.Enums;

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
