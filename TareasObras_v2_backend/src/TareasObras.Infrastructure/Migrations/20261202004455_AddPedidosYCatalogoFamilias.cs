using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TareasObras.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPedidosYCatalogoFamilias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LineaPedidoId",
                table: "MaterialesObra",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Acabados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Grupo = table.Column<int>(type: "integer", nullable: false),
                    ColorHex = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    IncrementoPorcentaje = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Acabados", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FamiliasMaterial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FamiliaPadreId = table.Column<Guid>(type: "uuid", nullable: true),
                    TipoComportamiento = table.Column<int>(type: "integer", nullable: false),
                    MaterialDefecto = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    UnidadDefecto = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    UnidadPrecioDefecto = table.Column<int>(type: "integer", nullable: false),
                    PermiteAcabado = table.Column<bool>(type: "boolean", nullable: false),
                    PermiteBicolor = table.Column<bool>(type: "boolean", nullable: false),
                    EsOptimizableCorte = table.Column<bool>(type: "boolean", nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FamiliasMaterial", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FamiliasMaterial_FamiliasMaterial_FamiliaPadreId",
                        column: x => x.FamiliaPadreId,
                        principalTable: "FamiliasMaterial",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pedidos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Numero = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ObraId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProveedorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Estado = table.Column<int>(type: "integer", nullable: false),
                    Origen = table.Column<int>(type: "integer", nullable: false),
                    FechaPedido = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaEntregaPrevista = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FechaRecepcion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DireccionEntrega = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ReferenciaProveedor = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Observaciones = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pedidos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pedidos_Obras_ObraId",
                        column: x => x.ObraId,
                        principalTable: "Obras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Pedidos_Proveedores_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ArticulosCatalogo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FamiliaMaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProveedorHabitualId = table.Column<Guid>(type: "uuid", nullable: true),
                    Referencia = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    UnidadBase = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    UnidadPrecioDefecto = table.Column<int>(type: "integer", nullable: false),
                    PrecioCosteBase = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    LargoComercialMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    PesoKgPorMetro = table.Column<decimal>(type: "numeric(8,3)", precision: 8, scale: 3, nullable: true),
                    DespunteMm = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    EsPerfilBicolor = table.Column<bool>(type: "boolean", nullable: false),
                    AnchoComercialMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    AltoComercialMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    EspesorMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    PesoKgPorM2 = table.Column<decimal>(type: "numeric(8,3)", precision: 8, scale: 3, nullable: true),
                    TieneSentidoVeta = table.Column<bool>(type: "boolean", nullable: false),
                    MinimoFacturableM2 = table.Column<decimal>(type: "numeric(6,3)", precision: 6, scale: 3, nullable: true),
                    UnidadesPorEnvase = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticulosCatalogo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ArticulosCatalogo_FamiliasMaterial_FamiliaMaterialId",
                        column: x => x.FamiliaMaterialId,
                        principalTable: "FamiliasMaterial",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ArticulosCatalogo_Proveedores_ProveedorHabitualId",
                        column: x => x.ProveedorHabitualId,
                        principalTable: "Proveedores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "LineasPedido",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PedidoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    FamiliaMaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    ArticuloCatalogoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Referencia = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Material = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    AcabadoId = table.Column<Guid>(type: "uuid", nullable: true),
                    AcabadoTexto = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    AcabadoInteriorId = table.Column<Guid>(type: "uuid", nullable: true),
                    AcabadoInteriorTexto = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Cantidad = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    CantidadRecibida = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    Unidad = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LargoMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    AnchoMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    AltoMm = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    EspesorMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    PesoUnitarioKg = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: true),
                    PesoTotalKg = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    PrecioUnitario = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    UnidadPrecio = table.Column<int>(type: "integer", nullable: false),
                    LineaPartidaId = table.Column<Guid>(type: "uuid", nullable: true),
                    TieneFormaEspecial = table.Column<bool>(type: "boolean", nullable: false),
                    FormaTipo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Observaciones = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LineasPedido", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LineasPedido_Acabados_AcabadoId",
                        column: x => x.AcabadoId,
                        principalTable: "Acabados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LineasPedido_Acabados_AcabadoInteriorId",
                        column: x => x.AcabadoInteriorId,
                        principalTable: "Acabados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LineasPedido_ArticulosCatalogo_ArticuloCatalogoId",
                        column: x => x.ArticuloCatalogoId,
                        principalTable: "ArticulosCatalogo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LineasPedido_FamiliasMaterial_FamiliaMaterialId",
                        column: x => x.FamiliaMaterialId,
                        principalTable: "FamiliasMaterial",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LineasPedido_LineasPartida_LineaPartidaId",
                        column: x => x.LineaPartidaId,
                        principalTable: "LineasPartida",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LineasPedido_Pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "Pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AdjuntosLineaPedido",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LineaPedidoId = table.Column<Guid>(type: "uuid", nullable: false),
                    TipoOrigen = table.Column<int>(type: "integer", nullable: false),
                    NombreArchivoOriginal = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    MimeType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ArchivoOriginalUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    GeometriaJson = table.Column<string>(type: "jsonb", nullable: true),
                    SvgLimpio = table.Column<string>(type: "text", nullable: true),
                    ReferenciaCara = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Observaciones = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdjuntosLineaPedido", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdjuntosLineaPedido_LineasPedido_LineaPedidoId",
                        column: x => x.LineaPedidoId,
                        principalTable: "LineasPedido",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ConfiguracionesNumeracion",
                columns: new[] { "Tipo", "Formato", "ReinicioAnual", "Relleno", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 4, "PED-{yyyy}-{n}", true, 4, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_MaterialesObra_LineaPedidoId",
                table: "MaterialesObra",
                column: "LineaPedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_Acabados_Codigo",
                table: "Acabados",
                column: "Codigo",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_AdjuntosLineaPedido_LineaPedidoId",
                table: "AdjuntosLineaPedido",
                column: "LineaPedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_ArticulosCatalogo_FamiliaMaterialId_Referencia",
                table: "ArticulosCatalogo",
                columns: new[] { "FamiliaMaterialId", "Referencia" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ArticulosCatalogo_ProveedorHabitualId",
                table: "ArticulosCatalogo",
                column: "ProveedorHabitualId");

            migrationBuilder.CreateIndex(
                name: "IX_FamiliasMaterial_Codigo",
                table: "FamiliasMaterial",
                column: "Codigo",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_FamiliasMaterial_FamiliaPadreId",
                table: "FamiliasMaterial",
                column: "FamiliaPadreId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasPedido_AcabadoId",
                table: "LineasPedido",
                column: "AcabadoId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasPedido_AcabadoInteriorId",
                table: "LineasPedido",
                column: "AcabadoInteriorId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasPedido_ArticuloCatalogoId",
                table: "LineasPedido",
                column: "ArticuloCatalogoId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasPedido_FamiliaMaterialId",
                table: "LineasPedido",
                column: "FamiliaMaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasPedido_LineaPartidaId",
                table: "LineasPedido",
                column: "LineaPartidaId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasPedido_PedidoId",
                table: "LineasPedido",
                column: "PedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_Numero",
                table: "Pedidos",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_ObraId",
                table: "Pedidos",
                column: "ObraId");

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_ProveedorId",
                table: "Pedidos",
                column: "ProveedorId");

            migrationBuilder.AddForeignKey(
                name: "FK_MaterialesObra_LineasPedido_LineaPedidoId",
                table: "MaterialesObra",
                column: "LineaPedidoId",
                principalTable: "LineasPedido",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MaterialesObra_LineasPedido_LineaPedidoId",
                table: "MaterialesObra");

            migrationBuilder.DropTable(
                name: "AdjuntosLineaPedido");

            migrationBuilder.DropTable(
                name: "LineasPedido");

            migrationBuilder.DropTable(
                name: "Acabados");

            migrationBuilder.DropTable(
                name: "ArticulosCatalogo");

            migrationBuilder.DropTable(
                name: "Pedidos");

            migrationBuilder.DropTable(
                name: "FamiliasMaterial");

            migrationBuilder.DropIndex(
                name: "IX_MaterialesObra_LineaPedidoId",
                table: "MaterialesObra");

            migrationBuilder.DeleteData(
                table: "ConfiguracionesNumeracion",
                keyColumn: "Tipo",
                keyValue: 4);

            migrationBuilder.DropColumn(
                name: "LineaPedidoId",
                table: "MaterialesObra");
        }
    }
}
