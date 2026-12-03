using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TareasObras.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConfiguracionEmpresa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS "ConfiguracionEmpresa" (
                    "Id" uuid NOT NULL,
                    "NombreComercial" character varying(150) NOT NULL,
                    "RazonSocial" character varying(200),
                    "CifNif" character varying(30),
                    "Direccion" character varying(300),
                    "CodigoPostal" character varying(15),
                    "Poblacion" character varying(120),
                    "Provincia" character varying(120),
                    "Telefono" character varying(40),
                    "Email" character varying(150),
                    "Web" character varying(200),
                    "DireccionTallerEntrega" character varying(300),
                    "NotasPiePedido" character varying(500),
                    "LogoUrl" character varying(500),
                    "LogoMimeType" character varying(100),
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone,
                    "CreatedBy" text,
                    "UpdatedBy" text,
                    "IsDeleted" boolean NOT NULL,
                    CONSTRAINT "PK_ConfiguracionEmpresa" PRIMARY KEY ("Id")
                );
                DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202112254_AddConfiguracionEmpresa';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionEmpresa");
        }
    }
}
