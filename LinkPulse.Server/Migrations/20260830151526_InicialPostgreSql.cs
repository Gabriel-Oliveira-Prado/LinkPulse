using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LinkPulse.Server.Migrations
{
    public partial class InicialPostgreSql : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdProprietario = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    EmailNormalizado = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    HashSenha = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    HashCodigoRecuperacao = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    SeloSeguranca = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TentativasFalhasLogin = table.Column<int>(type: "integer", nullable: false),
                    BloqueadoAte = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CriadoEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LinksEncurtados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uuid", nullable: true),
                    IdProprietario = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Codigo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    UrlOriginal = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    DominioPersonalizado = table.Column<string>(type: "character varying(253)", maxLength: 253, nullable: true),
                    Pasta = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Etiquetas = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiraEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LinksEncurtados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LinksEncurtados_Usuarios_IdUsuario",
                        column: x => x.IdUsuario,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Cliques",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdLink = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistradoEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Referenciador = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TipoDispositivo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    OrigemAcesso = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "direct")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cliques", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cliques_LinksEncurtados_IdLink",
                        column: x => x.IdLink,
                        principalTable: "LinksEncurtados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CliquesPendentes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdLink = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistradoEm = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Referenciador = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TipoDispositivo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    OrigemAcesso = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "direct")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CliquesPendentes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CliquesPendentes_LinksEncurtados_IdLink",
                        column: x => x.IdLink,
                        principalTable: "LinksEncurtados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cliques_IdLink_OrigemAcesso",
                table: "Cliques",
                columns: new[] { "IdLink", "OrigemAcesso" });

            migrationBuilder.CreateIndex(
                name: "IX_Cliques_IdLink_RegistradoEm",
                table: "Cliques",
                columns: new[] { "IdLink", "RegistradoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_CliquesPendentes_IdLink",
                table: "CliquesPendentes",
                column: "IdLink");

            migrationBuilder.CreateIndex(
                name: "IX_CliquesPendentes_RegistradoEm",
                table: "CliquesPendentes",
                column: "RegistradoEm");

            migrationBuilder.CreateIndex(
                name: "IX_LinksEncurtados_Codigo",
                table: "LinksEncurtados",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LinksEncurtados_DominioPersonalizado_Codigo",
                table: "LinksEncurtados",
                columns: new[] { "DominioPersonalizado", "Codigo" });

            migrationBuilder.CreateIndex(
                name: "IX_LinksEncurtados_IdProprietario_CriadoEm",
                table: "LinksEncurtados",
                columns: new[] { "IdProprietario", "CriadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_LinksEncurtados_IdProprietario_Pasta",
                table: "LinksEncurtados",
                columns: new[] { "IdProprietario", "Pasta" });

            migrationBuilder.CreateIndex(
                name: "IX_LinksEncurtados_IdUsuario",
                table: "LinksEncurtados",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_EmailNormalizado",
                table: "Usuarios",
                column: "EmailNormalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_IdProprietario",
                table: "Usuarios",
                column: "IdProprietario",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Cliques");

            migrationBuilder.DropTable(
                name: "CliquesPendentes");

            migrationBuilder.DropTable(
                name: "LinksEncurtados");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
