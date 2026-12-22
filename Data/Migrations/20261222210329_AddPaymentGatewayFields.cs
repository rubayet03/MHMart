using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MHMart.Data.Migrations;

/// <inheritdoc />
public partial class _20261222210329_AddPaymentGatewayFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "GatewayReference",
            table: "Orders",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PaidAt",
            table: "Orders",
            type: "timestamptz",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentStatus",
            table: "Orders",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Unpaid");

        migrationBuilder.AddColumn<string>(
            name: "TransactionId",
            table: "Orders",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.Sql(
            """
            UPDATE "Orders"
            SET "PaymentStatus" = 'Paid', "PaidAt" = COALESCE("UpdatedAt", "OrderDate")
            WHERE "Status" = 'Delivered';
            """);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_PaymentStatus",
            table: "Orders",
            column: "PaymentStatus");

        migrationBuilder.CreateIndex(
            name: "UX_Orders_TransactionId",
            table: "Orders",
            column: "TransactionId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Orders_PaymentStatus",
            table: "Orders");

        migrationBuilder.DropIndex(
            name: "UX_Orders_TransactionId",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "GatewayReference",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "PaidAt",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "PaymentStatus",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "TransactionId",
            table: "Orders");
    }
}
