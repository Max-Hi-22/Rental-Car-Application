using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IntegratedSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "account_action_tokens",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    account_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purpose = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    token_hash = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    failed_attempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    pending_email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_action_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_account_action_tokens_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "account_status_history",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    account_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    account_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    verification_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    effective_roles_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    actor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    effective_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_status_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_account_status_history_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_account_status_history_accounts_actor_id",
                        column: x => x.actor_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "cancellation_settlements",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    cancellation_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    eligible_advance_amount = table.Column<long>(type: "bigint", nullable: false),
                    cancellation_fee_amount = table.Column<long>(type: "bigint", nullable: false),
                    ordinary_refund_amount = table.Column<long>(type: "bigint", nullable: false),
                    reconciliation_pending = table.Column<bool>(type: "bit", nullable: false),
                    settled_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cancellation_settlements", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "identity_documents",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    account_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    document_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    document_version = table.Column<int>(type: "int", nullable: false),
                    file_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    document_number_encrypted = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    legal_name_encrypted = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                    license_category = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                    document_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    reviewed_by_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    rejection_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    is_current = table.Column<bool>(type: "bit", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identity_documents", x => x.id);
                    table.ForeignKey(
                        name: "FK_identity_documents_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_identity_documents_accounts_reviewed_by_id",
                        column: x => x.reviewed_by_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_identity_documents_files_file_id",
                        column: x => x.file_id,
                        principalSchema: "dbo",
                        principalTable: "files",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "owner_applications",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    account_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    application_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    review_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    reviewed_by_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_owner_applications", x => x.id);
                    table.ForeignKey(
                        name: "FK_owner_applications_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_owner_applications_accounts_reviewed_by_id",
                        column: x => x.reviewed_by_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "owner_settlements",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    settlement_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    recognized_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_owner_settlements", x => x.id);
                    table.CheckConstraint("CK_owner_settlements_status", "[settlement_status] IN ('PENDING','SETTLED_SIMULATED','REVERSED_SIMULATED')");
                    table.ForeignKey(
                        name: "FK_owner_settlements_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payment_audit_history",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    entity_type = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    entity_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    previous_status = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: true),
                    new_status = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: true),
                    actor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    source = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    sanitized_json = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_audit_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_payment_audit_history_accounts_actor_id",
                        column: x => x.actor_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payments",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_kind = table.Column<string>(type: "varchar(48)", nullable: false),
                    expected_amount = table.Column<long>(type: "bigint", nullable: false),
                    applied_amount = table.Column<long>(type: "bigint", nullable: false),
                    payment_record_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payments", x => x.id);
                    table.CheckConstraint("CK_payments_kind", "[payment_kind] IN ('ADVANCE','REMAINING')");
                    table.CheckConstraint("CK_payments_status", "[payment_record_status] IN ('UNPAID','PENDING','PAID','CLOSED','PARTIALLY_REFUNDED','REFUNDED')");
                });

            migrationBuilder.CreateTable(
                name: "promotions",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    creator_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    normalized_code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    discount_amount = table.Column<long>(type: "bigint", nullable: false),
                    funding_source = table.Column<string>(type: "varchar(48)", nullable: false),
                    promotion_scope = table.Column<string>(type: "varchar(48)", nullable: false),
                    promotion_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    prior_status = table.Column<string>(type: "varchar(48)", nullable: true),
                    starts_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ends_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    max_redemptions = table.Column<int>(type: "int", nullable: false),
                    per_account_limit = table.Column<int>(type: "int", nullable: false),
                    min_billable_days = table.Column<int>(type: "int", nullable: true),
                    promotion_version = table.Column<int>(type: "int", nullable: false),
                    maximum_funding_exposure = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_promotions", x => x.id);
                    table.CheckConstraint("CK_promotions_dates", "ends_at > starts_at AND promotion_version >= 1");
                    table.CheckConstraint("CK_promotions_exposure", "maximum_funding_exposure = discount_amount * CAST(max_redemptions AS bigint)");
                    table.CheckConstraint("CK_promotions_funding", "(funding_source = 'OWNER' AND owner_id IS NOT NULL AND owner_id = creator_id AND promotion_scope IN ('ALL_OWNER_VEHICLES','SELECTED_VEHICLES')) OR (funding_source = 'ADMIN' AND owner_id IS NULL AND promotion_scope IN ('ALL_PLATFORM','SELECTED_VEHICLES'))");
                    table.CheckConstraint("CK_promotions_limits", "discount_amount > 0 AND max_redemptions BETWEEN 1 AND 100000 AND per_account_limit BETWEEN 1 AND max_redemptions AND (min_billable_days IS NULL OR min_billable_days >= 1)");
                    table.CheckConstraint("CK_promotions_status", "promotion_status IN ('DRAFT','ACTIVE','INACTIVE','SUSPENDED','DELETED') AND ((promotion_status = 'DELETED' AND deleted_at IS NOT NULL) OR (promotion_status <> 'DELETED' AND deleted_at IS NULL)) AND ((promotion_status = 'SUSPENDED' AND prior_status IS NOT NULL AND prior_status IN ('ACTIVE','INACTIVE')) OR (promotion_status <> 'SUSPENDED' AND prior_status IS NULL))");
                    table.ForeignKey(
                        name: "FK_promotions_accounts_creator_id",
                        column: x => x.creator_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_promotions_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "rental_quotes",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renter_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    scheduled_start_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    scheduled_end_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    pricing_mode = table.Column<string>(type: "varchar(48)", nullable: false),
                    duration_minutes = table.Column<int>(type: "int", nullable: false),
                    billable_units = table.Column<int>(type: "int", nullable: false),
                    unit_rate = table.Column<long>(type: "bigint", nullable: false),
                    price_version = table.Column<int>(type: "int", nullable: false),
                    base_rental_fee = table.Column<long>(type: "bigint", nullable: false),
                    discount_amount = table.Column<long>(type: "bigint", nullable: false),
                    total_rental_fee = table.Column<long>(type: "bigint", nullable: false),
                    advance_payment_amount = table.Column<long>(type: "bigint", nullable: false),
                    remaining_rental_fee = table.Column<long>(type: "bigint", nullable: false),
                    admin_subsidy_amount = table.Column<long>(type: "bigint", nullable: false),
                    owner_discount_amount = table.Column<long>(type: "bigint", nullable: false),
                    owner_rental_entitlement = table.Column<long>(type: "bigint", nullable: false),
                    currency = table.Column<string>(type: "varchar(3)", nullable: false),
                    promotion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    promotion_version = table.Column<int>(type: "int", nullable: true),
                    promotion_code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    funding_source = table.Column<string>(type: "varchar(48)", nullable: false),
                    billing_policy_version = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    cancellation_policy_version = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    collateral_policy_version = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rental_quotes", x => x.id);
                    table.CheckConstraint("CK_rental_quotes_funding_source", "[funding_source] IN ('NONE','OWNER','ADMIN')");
                    table.CheckConstraint("CK_rental_quotes_pricing_mode", "[pricing_mode] IN ('HOURLY','DAILY')");
                    table.ForeignKey(
                        name: "FK_rental_quotes_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_rental_quotes_accounts_renter_id",
                        column: x => x.renter_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_identities",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    physical_identity_reference = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_identities", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "owner_settlement_entries",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    settlement_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    entry_kind = table.Column<string>(type: "varchar(48)", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    reversed_entry_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    source_event_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_owner_settlement_entries", x => x.id);
                    table.CheckConstraint("CK_owner_settlement_entries_kind", "[entry_kind] IN ('CUSTOMER_RENTAL','ADMIN_SUBSIDY','CANCELLATION_FEE','REVERSAL')");
                    table.ForeignKey(
                        name: "FK_owner_settlement_entries_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_owner_settlement_entries_owner_settlement_entries_reversed_entry_id",
                        column: x => x.reversed_entry_id,
                        principalSchema: "dbo",
                        principalTable: "owner_settlement_entries",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_owner_settlement_entries_owner_settlements_settlement_id",
                        column: x => x.settlement_id,
                        principalSchema: "dbo",
                        principalTable: "owner_settlements",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payment_sessions",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_method = table.Column<string>(type: "varchar(48)", nullable: false),
                    merchant_reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    expected_amount = table.Column<long>(type: "bigint", nullable: false),
                    session_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    cash_due_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_sessions", x => x.id);
                    table.CheckConstraint("CK_payment_sessions_method", "[payment_method] IN ('VNPAY','CASH_SIMULATED')");
                    table.CheckConstraint("CK_payment_sessions_status", "[session_status] IN ('PENDING','SUCCEEDED','FAILED','EXPIRED','CLOSED','UNKNOWN')");
                    table.ForeignKey(
                        name: "FK_payment_sessions_payments_payment_id",
                        column: x => x.payment_id,
                        principalSchema: "dbo",
                        principalTable: "payments",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "bookings",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renter_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_identity_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    quote_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    scheduled_start_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    scheduled_end_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    pricing_mode = table.Column<string>(type: "varchar(48)", nullable: false),
                    duration_minutes = table.Column<int>(type: "int", nullable: false),
                    billable_units = table.Column<int>(type: "int", nullable: false),
                    unit_rate = table.Column<long>(type: "bigint", nullable: false),
                    base_rental_fee = table.Column<long>(type: "bigint", nullable: false),
                    discount_amount = table.Column<long>(type: "bigint", nullable: false),
                    total_rental_fee = table.Column<long>(type: "bigint", nullable: false),
                    advance_payment_amount = table.Column<long>(type: "bigint", nullable: false),
                    remaining_rental_fee = table.Column<long>(type: "bigint", nullable: false),
                    admin_subsidy_amount = table.Column<long>(type: "bigint", nullable: false),
                    owner_discount_amount = table.Column<long>(type: "bigint", nullable: false),
                    owner_rental_entitlement = table.Column<long>(type: "bigint", nullable: false),
                    state_version = table.Column<int>(type: "int", nullable: false),
                    currency = table.Column<string>(type: "varchar(3)", nullable: false),
                    billing_policy_version = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    cancellation_policy_version = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    collateral_policy_version = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    promotion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    promotion_version = table.Column<int>(type: "int", nullable: true),
                    promotion_code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    funding_source = table.Column<string>(type: "varchar(48)", nullable: false),
                    collateral_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    collateral_acknowledged = table.Column<bool>(type: "bit", nullable: false),
                    vehicle_snapshot_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    pickup_address_snapshot = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    booking_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    response_deadline_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    hold_expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    confirmed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    cancellation_reason_code = table.Column<string>(type: "varchar(48)", nullable: true),
                    transition_source = table.Column<string>(type: "varchar(48)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bookings", x => x.id);
                    table.CheckConstraint("CK_bookings_collateral", "[collateral_acknowledged] = 1");
                    table.CheckConstraint("CK_bookings_currency", "[currency] = 'VND'");
                    table.CheckConstraint("CK_bookings_money", "[unit_rate] >= 0 AND [base_rental_fee] >= 0 AND [discount_amount] >= 0 AND [total_rental_fee] >= 0 AND [advance_payment_amount] >= 0 AND [remaining_rental_fee] >= 0 AND [admin_subsidy_amount] >= 0 AND [owner_discount_amount] >= 0 AND [owner_rental_entitlement] >= 0 AND [total_rental_fee] = [base_rental_fee] - [discount_amount] AND [advance_payment_amount] + [remaining_rental_fee] = [total_rental_fee] AND [owner_rental_entitlement] = [total_rental_fee] + [admin_subsidy_amount] AND [discount_amount] = [admin_subsidy_amount] + [owner_discount_amount]");
                    table.CheckConstraint("CK_bookings_party", "[renter_id] <> [owner_id]");
                    table.CheckConstraint("CK_bookings_period", "[scheduled_start_at] < [scheduled_end_at] AND [duration_minutes] BETWEEN 120 AND 43200");
                    table.CheckConstraint("CK_bookings_state", "[state_version] >= 1 AND [booking_status] IN ('PENDING','ACCEPTED','CONFIRMED','IN_PROGRESS','COMPLETED','REJECTED','CANCELLED','EXPIRED')");
                    table.CheckConstraint("CK_bookings_units", "[billable_units] > 0");
                    table.ForeignKey(
                        name: "FK_bookings_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_bookings_accounts_renter_id",
                        column: x => x.renter_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_bookings_promotions_promotion_id",
                        column: x => x.promotion_id,
                        principalSchema: "dbo",
                        principalTable: "promotions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "promotion_vehicles",
                schema: "dbo",
                columns: table => new
                {
                    promotion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_promotion_vehicles", x => new { x.promotion_id, x.vehicle_id });
                    table.ForeignKey(
                        name: "FK_promotion_vehicles_promotions_promotion_id",
                        column: x => x.promotion_id,
                        principalSchema: "dbo",
                        principalTable: "promotions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicles",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_identity_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    license_plate = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    normalized_license_plate = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    brand = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    model = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    manufacture_year = table.Column<int>(type: "int", nullable: false),
                    vehicle_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    transmission_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    fuel_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    seating_capacity = table.Column<int>(type: "int", nullable: false),
                    hourly_rate = table.Column<long>(type: "bigint", nullable: false),
                    daily_rate = table.Column<long>(type: "bigint", nullable: false),
                    price_version = table.Column<int>(type: "int", nullable: false),
                    province_code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    district_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    pickup_address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    approval_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    listing_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    prior_listing_status = table.Column<string>(type: "varchar(48)", nullable: true),
                    inspection_required = table.Column<bool>(type: "bit", nullable: false),
                    publish_on_approval = table.Column<bool>(type: "bit", nullable: false),
                    approval_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicles", x => x.id);
                    table.CheckConstraint("CK_vehicle_active", "[listing_status] <> 'ACTIVE' OR [approval_status] = 'APPROVED'");
                    table.CheckConstraint("CK_vehicle_deleted", "([listing_status] = 'DELETED' AND [deleted_at] IS NOT NULL) OR ([listing_status] <> 'DELETED' AND [deleted_at] IS NULL)");
                    table.CheckConstraint("CK_vehicle_rates", "[hourly_rate] > 0 AND [daily_rate] > 0 AND [price_version] > 0");
                    table.CheckConstraint("CK_vehicle_seats", "[seating_capacity] BETWEEN 2 AND 9");
                    table.ForeignKey(
                        name: "FK_vehicles_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicles_vehicle_identities_vehicle_identity_id",
                        column: x => x.vehicle_identity_id,
                        principalSchema: "dbo",
                        principalTable: "vehicle_identities",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payment_transactions",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    session_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    gateway_reference = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    payment_method = table.Column<string>(type: "varchar(48)", nullable: false),
                    transaction_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    application_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    currency = table.Column<string>(type: "varchar(3)", nullable: false),
                    gateway_paid_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    callback_received_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    verified_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    applied_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    is_simulated = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_transactions", x => x.id);
                    table.CheckConstraint("CK_payment_transactions_application", "[application_status] IN ('PENDING_APPLICATION','APPLIED','CANCELLATION_ONLY','UNAPPLIED')");
                    table.CheckConstraint("CK_payment_transactions_method", "[payment_method] IN ('VNPAY','CASH_SIMULATED')");
                    table.CheckConstraint("CK_payment_transactions_status", "[transaction_status] IN ('VERIFIED_SUCCESS','FAILED','UNKNOWN','LATE_SUCCESS','DUPLICATE_SUCCESS')");
                    table.ForeignKey(
                        name: "FK_payment_transactions_payment_sessions_session_id",
                        column: x => x.session_id,
                        principalSchema: "dbo",
                        principalTable: "payment_sessions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payment_transactions_payments_payment_id",
                        column: x => x.payment_id,
                        principalSchema: "dbo",
                        principalTable: "payments",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "booking_cancellations",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    actor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    cancellation_reason_code = table.Column<string>(type: "varchar(48)", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    previous_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    cancelled_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    policy_version = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    fee_rate_bps = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_cancellations", x => x.id);
                    table.CheckConstraint("CK_booking_cancellation_rate", "[fee_rate_bps] BETWEEN 0 AND 10000");
                    table.ForeignKey(
                        name: "FK_booking_cancellations_accounts_actor_id",
                        column: x => x.actor_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_booking_cancellations_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dbo",
                        principalTable: "bookings",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "booking_exceptions",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    exception_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    exception_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    is_blocking = table.Column<bool>(type: "bit", nullable: false),
                    opened_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    resolved_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    resolved_by_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    resolution = table.Column<string>(type: "varchar(48)", nullable: true),
                    resolution_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_exceptions", x => x.id);
                    table.CheckConstraint("CK_booking_exception_status", "[exception_status] IN ('OPEN','RESOLVED','DISMISSED')");
                    table.CheckConstraint("CK_booking_exception_type", "[exception_type] IN ('RENTER_NO_SHOW','OWNER_NO_SHOW','VEHICLE_MISMATCH','COLLATERAL_UNAVAILABLE','VEHICLE_UNAVAILABLE','ELIGIBILITY_FAILED','TRIP_OVERDUE','TRIP_EARLY_END','FALSE_TRIP_STATUS','OTHER')");
                    table.ForeignKey(
                        name: "FK_booking_exceptions_accounts_resolved_by_id",
                        column: x => x.resolved_by_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_booking_exceptions_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dbo",
                        principalTable: "bookings",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "booking_reservations",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    start_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    scheduled_end_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    blocked_until_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    reservation_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    hold_expires_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    released_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_reservations", x => x.id);
                    table.CheckConstraint("CK_booking_reservations_period", "[start_at] < [scheduled_end_at] AND [blocked_until_at] >= [scheduled_end_at]");
                    table.CheckConstraint("CK_booking_reservations_status", "[reservation_status] IN ('HELD','RESERVED','RELEASED')");
                    table.ForeignKey(
                        name: "FK_booking_reservations_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dbo",
                        principalTable: "bookings",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "booking_status_history",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    previous_status = table.Column<string>(type: "varchar(48)", nullable: true),
                    new_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    transition_source = table.Column<string>(type: "varchar(48)", nullable: false),
                    actor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    effective_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    state_version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_status_history", x => x.id);
                    table.CheckConstraint("CK_booking_status_history_version", "[state_version] >= 1");
                    table.ForeignKey(
                        name: "FK_booking_status_history_accounts_actor_id",
                        column: x => x.actor_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_booking_status_history_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dbo",
                        principalTable: "bookings",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "promotion_redemptions",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    promotion_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renter_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    promotion_version = table.Column<int>(type: "int", nullable: false),
                    code_snapshot = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    discount_amount = table.Column<long>(type: "bigint", nullable: false),
                    funding_source = table.Column<string>(type: "varchar(48)", nullable: false),
                    funding_owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    redemption_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    reserved_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    consumed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    released_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    release_reason = table.Column<string>(type: "varchar(48)", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_promotion_redemptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_promotion_redemptions_accounts_funding_owner_id",
                        column: x => x.funding_owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_promotion_redemptions_accounts_renter_id",
                        column: x => x.renter_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_promotion_redemptions_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dbo",
                        principalTable: "bookings",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_promotion_redemptions_promotions_promotion_id",
                        column: x => x.promotion_id,
                        principalSchema: "dbo",
                        principalTable: "promotions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_reviews",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_identity_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renter_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    rating = table.Column<int>(type: "int", nullable: false),
                    comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    moderation_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    hidden_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_reviews", x => x.id);
                    table.CheckConstraint("CK_vehicle_reviews_rating", "[rating] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_vehicle_reviews_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_reviews_accounts_renter_id",
                        column: x => x.renter_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_reviews_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dbo",
                        principalTable: "bookings",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_documents",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    file_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    document_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    document_version = table.Column<int>(type: "int", nullable: false),
                    document_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    expires_on = table.Column<DateOnly>(type: "date", nullable: true),
                    is_current = table.Column<bool>(type: "bit", nullable: false),
                    reviewed_by_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    rejection_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    uploaded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_documents", x => x.id);
                    table.CheckConstraint("CK_vehicle_doc_version", "[document_version] > 0");
                    table.ForeignKey(
                        name: "FK_vehicle_documents_accounts_reviewed_by_id",
                        column: x => x.reviewed_by_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_documents_files_file_id",
                        column: x => x.file_id,
                        principalSchema: "dbo",
                        principalTable: "files",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_documents_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalSchema: "dbo",
                        principalTable: "vehicles",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_images",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    file_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_images", x => x.id);
                    table.ForeignKey(
                        name: "FK_vehicle_images_files_file_id",
                        column: x => x.file_id,
                        principalSchema: "dbo",
                        principalTable: "files",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_images_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalSchema: "dbo",
                        principalTable: "vehicles",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_listing_history",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    approval_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    listing_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    is_document_eligible = table.Column<bool>(type: "bit", nullable: false),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    actor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    effective_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_listing_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_vehicle_listing_history_accounts_actor_id",
                        column: x => x.actor_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_listing_history_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalSchema: "dbo",
                        principalTable: "vehicles",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_ownership_history",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_identity_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    start_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    end_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_ownership_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_vehicle_ownership_history_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_ownership_history_vehicle_identities_vehicle_identity_id",
                        column: x => x.vehicle_identity_id,
                        principalSchema: "dbo",
                        principalTable: "vehicle_identities",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_ownership_history_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalSchema: "dbo",
                        principalTable: "vehicles",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_unavailable_periods",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    start_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    end_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_unavailable_periods", x => x.id);
                    table.CheckConstraint("CK_vehicle_period", "[end_at] > [start_at]");
                    table.ForeignKey(
                        name: "FK_vehicle_unavailable_periods_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalSchema: "dbo",
                        principalTable: "vehicles",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "payment_applications",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    decision = table.Column<string>(type: "varchar(48)", nullable: false),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_applications", x => x.id);
                    table.CheckConstraint("CK_payment_applications_decision", "[decision] IN ('APPLY','IGNORE_REPEAT','REFUND_UNAPPLIED','RECONCILE_CANCELLATION')");
                    table.ForeignKey(
                        name: "FK_payment_applications_payment_transactions_transaction_id",
                        column: x => x.transaction_id,
                        principalSchema: "dbo",
                        principalTable: "payment_transactions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_payment_applications_payments_payment_id",
                        column: x => x.payment_id,
                        principalSchema: "dbo",
                        principalTable: "payments",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "refunds",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    cancellation_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    refund_purpose = table.Column<string>(type: "varchar(48)", nullable: false),
                    amount = table.Column<long>(type: "bigint", nullable: false),
                    refund_method = table.Column<string>(type: "varchar(48)", nullable: false),
                    refund_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    provider_ref = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    refunded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refunds", x => x.id);
                    table.CheckConstraint("CK_refunds_method", "[refund_method] IN ('VNPAY','CASH_SIMULATED')");
                    table.CheckConstraint("CK_refunds_purpose", "[refund_purpose] IN ('CANCELLATION','LATE_SUCCESS','DUPLICATE','NO_TRIP_CORRECTION')");
                    table.CheckConstraint("CK_refunds_status", "[refund_status] IN ('PENDING','SUCCEEDED','FAILED','UNKNOWN')");
                    table.ForeignKey(
                        name: "FK_refunds_payment_transactions_transaction_id",
                        column: x => x.transaction_id,
                        principalSchema: "dbo",
                        principalTable: "payment_transactions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "exception_reports",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    exception_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    reporter_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    exception_type = table.Column<string>(type: "varchar(48)", nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exception_reports", x => x.id);
                    table.ForeignKey(
                        name: "FK_exception_reports_accounts_reporter_id",
                        column: x => x.reporter_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_exception_reports_booking_exceptions_exception_id",
                        column: x => x.exception_id,
                        principalSchema: "dbo",
                        principalTable: "booking_exceptions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_safety_blocks",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    booking_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    exception_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    blocked_from_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    released_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    known_safe_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    release_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    released_by_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_safety_blocks", x => x.id);
                    table.CheckConstraint("CK_safety_block_release", "([released_at] IS NULL AND [known_safe_at] IS NULL AND [released_by_id] IS NULL AND [release_reason] IS NULL) OR ([released_at] IS NOT NULL AND [known_safe_at] IS NOT NULL AND [released_by_id] IS NOT NULL AND [release_reason] IS NOT NULL AND [known_safe_at] <= [released_at])");
                    table.ForeignKey(
                        name: "FK_vehicle_safety_blocks_accounts_released_by_id",
                        column: x => x.released_by_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_safety_blocks_booking_exceptions_exception_id",
                        column: x => x.exception_id,
                        principalSchema: "dbo",
                        principalTable: "booking_exceptions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_safety_blocks_bookings_booking_id",
                        column: x => x.booking_id,
                        principalSchema: "dbo",
                        principalTable: "bookings",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "promotion_redemption_history",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    redemption_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    previous_status = table.Column<string>(type: "varchar(48)", nullable: true),
                    new_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    reason_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_promotion_redemption_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_promotion_redemption_history_promotion_redemptions_redemption_id",
                        column: x => x.redemption_id,
                        principalSchema: "dbo",
                        principalTable: "promotion_redemptions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "vehicle_review_replies",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    review_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    owner_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    moderation_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    hidden_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicle_review_replies", x => x.id);
                    table.ForeignKey(
                        name: "FK_vehicle_review_replies_accounts_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_vehicle_review_replies_vehicle_reviews_review_id",
                        column: x => x.review_id,
                        principalSchema: "dbo",
                        principalTable: "vehicle_reviews",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "refund_attempts",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    refund_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    attempt_number = table.Column<int>(type: "int", nullable: false),
                    provider_request_ref = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    attempt_status = table.Column<string>(type: "varchar(48)", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    responded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    sanitized_result_json = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refund_attempts", x => x.id);
                    table.CheckConstraint("CK_refund_attempts_status", "[attempt_status] IN ('PENDING','SUCCEEDED','FAILED','UNKNOWN')");
                    table.ForeignKey(
                        name: "FK_refund_attempts_refunds_refund_id",
                        column: x => x.refund_id,
                        principalSchema: "dbo",
                        principalTable: "refunds",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "review_history",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    review_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    reply_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    actor_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    action = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    before_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    after_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_review_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_review_history_accounts_actor_id",
                        column: x => x.actor_id,
                        principalSchema: "dbo",
                        principalTable: "accounts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_review_history_vehicle_review_replies_reply_id",
                        column: x => x.reply_id,
                        principalSchema: "dbo",
                        principalTable: "vehicle_review_replies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_review_history_vehicle_reviews_review_id",
                        column: x => x.review_id,
                        principalSchema: "dbo",
                        principalTable: "vehicle_reviews",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_action_tokens_account_id_purpose_created_at",
                schema: "dbo",
                table: "account_action_tokens",
                columns: new[] { "account_id", "purpose", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_account_action_tokens_token_hash",
                schema: "dbo",
                table: "account_action_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_account_status_history_account_id_effective_at",
                schema: "dbo",
                table: "account_status_history",
                columns: new[] { "account_id", "effective_at" });

            migrationBuilder.CreateIndex(
                name: "IX_account_status_history_actor_id",
                schema: "dbo",
                table: "account_status_history",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_booking_cancellations_actor_id",
                schema: "dbo",
                table: "booking_cancellations",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_booking_cancellations_booking_id",
                schema: "dbo",
                table: "booking_cancellations",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_booking_exceptions_booking_id",
                schema: "dbo",
                table: "booking_exceptions",
                column: "booking_id",
                unique: true,
                filter: "[exception_status] = 'OPEN'");

            migrationBuilder.CreateIndex(
                name: "IX_booking_exceptions_resolved_by_id",
                schema: "dbo",
                table: "booking_exceptions",
                column: "resolved_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_booking_reservations_booking_id",
                schema: "dbo",
                table: "booking_reservations",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_booking_reservations_vehicle_id_reservation_status_start_at_blocked_until_at",
                schema: "dbo",
                table: "booking_reservations",
                columns: new[] { "vehicle_id", "reservation_status", "start_at", "blocked_until_at" });

            migrationBuilder.CreateIndex(
                name: "IX_booking_status_history_actor_id",
                schema: "dbo",
                table: "booking_status_history",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_booking_status_history_booking_id_state_version",
                schema: "dbo",
                table: "booking_status_history",
                columns: new[] { "booking_id", "state_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bookings_booking_status_hold_expires_at",
                schema: "dbo",
                table: "bookings",
                columns: new[] { "booking_status", "hold_expires_at" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_booking_status_response_deadline_at",
                schema: "dbo",
                table: "bookings",
                columns: new[] { "booking_status", "response_deadline_at" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_owner_id_scheduled_start_at",
                schema: "dbo",
                table: "bookings",
                columns: new[] { "owner_id", "scheduled_start_at" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_promotion_id",
                schema: "dbo",
                table: "bookings",
                column: "promotion_id");

            migrationBuilder.CreateIndex(
                name: "IX_bookings_quote_id",
                schema: "dbo",
                table: "bookings",
                column: "quote_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_bookings_renter_id_scheduled_start_at",
                schema: "dbo",
                table: "bookings",
                columns: new[] { "renter_id", "scheduled_start_at" });

            migrationBuilder.CreateIndex(
                name: "IX_bookings_vehicle_identity_id_booking_status_scheduled_start_at",
                schema: "dbo",
                table: "bookings",
                columns: new[] { "vehicle_identity_id", "booking_status", "scheduled_start_at" });

            migrationBuilder.CreateIndex(
                name: "IX_cancellation_settlements_booking_id",
                schema: "dbo",
                table: "cancellation_settlements",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_cancellation_settlements_cancellation_id",
                schema: "dbo",
                table: "cancellation_settlements",
                column: "cancellation_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cancellation_settlements_reconciliation_pending",
                schema: "dbo",
                table: "cancellation_settlements",
                column: "reconciliation_pending");

            migrationBuilder.CreateIndex(
                name: "IX_exception_reports_exception_id",
                schema: "dbo",
                table: "exception_reports",
                column: "exception_id");

            migrationBuilder.CreateIndex(
                name: "IX_exception_reports_reporter_id",
                schema: "dbo",
                table: "exception_reports",
                column: "reporter_id");

            migrationBuilder.CreateIndex(
                name: "IX_identity_documents_account_id_document_type",
                schema: "dbo",
                table: "identity_documents",
                columns: new[] { "account_id", "document_type" },
                unique: true,
                filter: "[is_current] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_identity_documents_account_id_document_type_document_version",
                schema: "dbo",
                table: "identity_documents",
                columns: new[] { "account_id", "document_type", "document_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_identity_documents_file_id",
                schema: "dbo",
                table: "identity_documents",
                column: "file_id");

            migrationBuilder.CreateIndex(
                name: "IX_identity_documents_reviewed_by_id",
                schema: "dbo",
                table: "identity_documents",
                column: "reviewed_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_owner_applications_account_id",
                schema: "dbo",
                table: "owner_applications",
                column: "account_id",
                unique: true,
                filter: "[application_status] = 'PENDING'");

            migrationBuilder.CreateIndex(
                name: "IX_owner_applications_reviewed_by_id",
                schema: "dbo",
                table: "owner_applications",
                column: "reviewed_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_owner_settlement_entries_booking_id",
                schema: "dbo",
                table: "owner_settlement_entries",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_owner_settlement_entries_owner_id",
                schema: "dbo",
                table: "owner_settlement_entries",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_owner_settlement_entries_recorded_at",
                schema: "dbo",
                table: "owner_settlement_entries",
                column: "recorded_at");

            migrationBuilder.CreateIndex(
                name: "IX_owner_settlement_entries_settlement_id",
                schema: "dbo",
                table: "owner_settlement_entries",
                column: "settlement_id");

            migrationBuilder.CreateIndex(
                name: "UX_owner_settlement_entries_reversed_entry",
                schema: "dbo",
                table: "owner_settlement_entries",
                column: "reversed_entry_id",
                unique: true,
                filter: "[reversed_entry_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_owner_settlement_entries_source_kind_reversed",
                schema: "dbo",
                table: "owner_settlement_entries",
                columns: new[] { "source_event_id", "entry_kind", "reversed_entry_id" },
                unique: true,
                filter: "[reversed_entry_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_owner_settlements_booking_id",
                schema: "dbo",
                table: "owner_settlements",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_owner_settlements_owner_id",
                schema: "dbo",
                table: "owner_settlements",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_owner_settlements_settlement_status",
                schema: "dbo",
                table: "owner_settlements",
                column: "settlement_status");

            migrationBuilder.CreateIndex(
                name: "IX_payment_applications_booking_id",
                schema: "dbo",
                table: "payment_applications",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_applications_payment_id",
                schema: "dbo",
                table: "payment_applications",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_applications_transaction_id",
                schema: "dbo",
                table: "payment_applications",
                column: "transaction_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_payment_applications_payment_id_eligible",
                schema: "dbo",
                table: "payment_applications",
                column: "payment_id",
                unique: true,
                filter: "[decision] IN ('APPLY','RECONCILE_CANCELLATION')");

            migrationBuilder.CreateIndex(
                name: "IX_payment_audit_history_actor_id",
                schema: "dbo",
                table: "payment_audit_history",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_audit_history_booking_id",
                schema: "dbo",
                table: "payment_audit_history",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_audit_history_entity_type_entity_id",
                schema: "dbo",
                table: "payment_audit_history",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_audit_history_recorded_at",
                schema: "dbo",
                table: "payment_audit_history",
                column: "recorded_at");

            migrationBuilder.CreateIndex(
                name: "IX_payment_sessions_booking_id",
                schema: "dbo",
                table: "payment_sessions",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_sessions_merchant_reference",
                schema: "dbo",
                table: "payment_sessions",
                column: "merchant_reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_sessions_payment_id",
                schema: "dbo",
                table: "payment_sessions",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_sessions_session_status",
                schema: "dbo",
                table: "payment_sessions",
                column: "session_status");

            migrationBuilder.CreateIndex(
                name: "UX_payment_sessions_payment_id_active",
                schema: "dbo",
                table: "payment_sessions",
                column: "payment_id",
                unique: true,
                filter: "[session_status] IN ('PENDING','UNKNOWN')");

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_booking_id",
                schema: "dbo",
                table: "payment_transactions",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_created_at",
                schema: "dbo",
                table: "payment_transactions",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_payment_id",
                schema: "dbo",
                table: "payment_transactions",
                column: "payment_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_session_id",
                schema: "dbo",
                table: "payment_transactions",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_transaction_status",
                schema: "dbo",
                table: "payment_transactions",
                column: "transaction_status");

            migrationBuilder.CreateIndex(
                name: "UX_payment_transactions_method_reference_success",
                schema: "dbo",
                table: "payment_transactions",
                columns: new[] { "payment_method", "gateway_reference" },
                unique: true,
                filter: "[gateway_reference] IS NOT NULL AND [transaction_status] IN ('VERIFIED_SUCCESS','LATE_SUCCESS','DUPLICATE_SUCCESS')");

            migrationBuilder.CreateIndex(
                name: "IX_payments_booking_id_payment_kind",
                schema: "dbo",
                table: "payments",
                columns: new[] { "booking_id", "payment_kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_payment_record_status",
                schema: "dbo",
                table: "payments",
                column: "payment_record_status");

            migrationBuilder.CreateIndex(
                name: "IX_promotion_redemption_history_redemption_id",
                schema: "dbo",
                table: "promotion_redemption_history",
                column: "redemption_id");

            migrationBuilder.CreateIndex(
                name: "IX_promotion_redemptions_booking_id",
                schema: "dbo",
                table: "promotion_redemptions",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_promotion_redemptions_funding_owner_id",
                schema: "dbo",
                table: "promotion_redemptions",
                column: "funding_owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_promotion_redemptions_promotion_id_redemption_status",
                schema: "dbo",
                table: "promotion_redemptions",
                columns: new[] { "promotion_id", "redemption_status" });

            migrationBuilder.CreateIndex(
                name: "IX_promotion_redemptions_promotion_id_renter_id_redemption_status",
                schema: "dbo",
                table: "promotion_redemptions",
                columns: new[] { "promotion_id", "renter_id", "redemption_status" });

            migrationBuilder.CreateIndex(
                name: "IX_promotion_redemptions_renter_id",
                schema: "dbo",
                table: "promotion_redemptions",
                column: "renter_id");

            migrationBuilder.CreateIndex(
                name: "IX_promotion_vehicles_vehicle_id",
                schema: "dbo",
                table: "promotion_vehicles",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "IX_promotions_creator_id",
                schema: "dbo",
                table: "promotions",
                column: "creator_id");

            migrationBuilder.CreateIndex(
                name: "IX_promotions_normalized_code",
                schema: "dbo",
                table: "promotions",
                column: "normalized_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_promotions_owner_id_promotion_status",
                schema: "dbo",
                table: "promotions",
                columns: new[] { "owner_id", "promotion_status" });

            migrationBuilder.CreateIndex(
                name: "IX_promotions_promotion_status_starts_at_ends_at",
                schema: "dbo",
                table: "promotions",
                columns: new[] { "promotion_status", "starts_at", "ends_at" });

            migrationBuilder.CreateIndex(
                name: "IX_refund_attempts_provider_request_ref",
                schema: "dbo",
                table: "refund_attempts",
                column: "provider_request_ref",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refund_attempts_refund_id_attempt_number",
                schema: "dbo",
                table: "refund_attempts",
                columns: new[] { "refund_id", "attempt_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refunds_booking_id",
                schema: "dbo",
                table: "refunds",
                column: "booking_id");

            migrationBuilder.CreateIndex(
                name: "IX_refunds_cancellation_id",
                schema: "dbo",
                table: "refunds",
                column: "cancellation_id");

            migrationBuilder.CreateIndex(
                name: "IX_refunds_refund_status",
                schema: "dbo",
                table: "refunds",
                column: "refund_status");

            migrationBuilder.CreateIndex(
                name: "IX_refunds_transaction_id",
                schema: "dbo",
                table: "refunds",
                column: "transaction_id");

            migrationBuilder.CreateIndex(
                name: "UX_refunds_provider_ref",
                schema: "dbo",
                table: "refunds",
                column: "provider_ref",
                unique: true,
                filter: "[provider_ref] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_rental_quotes_expires_at",
                schema: "dbo",
                table: "rental_quotes",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_rental_quotes_owner_id",
                schema: "dbo",
                table: "rental_quotes",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_rental_quotes_renter_id",
                schema: "dbo",
                table: "rental_quotes",
                column: "renter_id");

            migrationBuilder.CreateIndex(
                name: "IX_rental_quotes_vehicle_id",
                schema: "dbo",
                table: "rental_quotes",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "IX_review_history_actor_id",
                schema: "dbo",
                table: "review_history",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_review_history_reply_id",
                schema: "dbo",
                table: "review_history",
                column: "reply_id");

            migrationBuilder.CreateIndex(
                name: "IX_review_history_review_id",
                schema: "dbo",
                table: "review_history",
                column: "review_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_documents_file_id",
                schema: "dbo",
                table: "vehicle_documents",
                column: "file_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_documents_reviewed_by_id",
                schema: "dbo",
                table: "vehicle_documents",
                column: "reviewed_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_documents_vehicle_id_document_type",
                schema: "dbo",
                table: "vehicle_documents",
                columns: new[] { "vehicle_id", "document_type" },
                unique: true,
                filter: "[is_current] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_documents_vehicle_id_document_type_document_version",
                schema: "dbo",
                table: "vehicle_documents",
                columns: new[] { "vehicle_id", "document_type", "document_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_identities_physical_identity_reference",
                schema: "dbo",
                table: "vehicle_identities",
                column: "physical_identity_reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_images_file_id",
                schema: "dbo",
                table: "vehicle_images",
                column: "file_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_images_vehicle_id",
                schema: "dbo",
                table: "vehicle_images",
                column: "vehicle_id",
                unique: true,
                filter: "[is_primary] = 1 AND [deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_listing_history_actor_id",
                schema: "dbo",
                table: "vehicle_listing_history",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_listing_history_vehicle_id",
                schema: "dbo",
                table: "vehicle_listing_history",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_ownership_history_owner_id",
                schema: "dbo",
                table: "vehicle_ownership_history",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_ownership_history_vehicle_id",
                schema: "dbo",
                table: "vehicle_ownership_history",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_ownership_history_vehicle_identity_id",
                schema: "dbo",
                table: "vehicle_ownership_history",
                column: "vehicle_identity_id",
                unique: true,
                filter: "[end_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_review_replies_owner_id",
                schema: "dbo",
                table: "vehicle_review_replies",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_review_replies_review_id",
                schema: "dbo",
                table: "vehicle_review_replies",
                column: "review_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_reviews_booking_id",
                schema: "dbo",
                table: "vehicle_reviews",
                column: "booking_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_reviews_owner_id",
                schema: "dbo",
                table: "vehicle_reviews",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_reviews_renter_id",
                schema: "dbo",
                table: "vehicle_reviews",
                column: "renter_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_reviews_vehicle_identity_id",
                schema: "dbo",
                table: "vehicle_reviews",
                column: "vehicle_identity_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_safety_blocks_booking_id",
                schema: "dbo",
                table: "vehicle_safety_blocks",
                column: "booking_id",
                unique: true,
                filter: "[released_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_safety_blocks_exception_id",
                schema: "dbo",
                table: "vehicle_safety_blocks",
                column: "exception_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_safety_blocks_released_by_id",
                schema: "dbo",
                table: "vehicle_safety_blocks",
                column: "released_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_safety_blocks_vehicle_id_released_at",
                schema: "dbo",
                table: "vehicle_safety_blocks",
                columns: new[] { "vehicle_id", "released_at" });

            migrationBuilder.CreateIndex(
                name: "IX_vehicle_unavailable_periods_vehicle_id_start_at_end_at",
                schema: "dbo",
                table: "vehicle_unavailable_periods",
                columns: new[] { "vehicle_id", "start_at", "end_at" });

            migrationBuilder.CreateIndex(
                name: "IX_vehicles_approval_status_listing_status_province_code",
                schema: "dbo",
                table: "vehicles",
                columns: new[] { "approval_status", "listing_status", "province_code" });

            migrationBuilder.CreateIndex(
                name: "IX_vehicles_normalized_license_plate",
                schema: "dbo",
                table: "vehicles",
                column: "normalized_license_plate",
                unique: true,
                filter: "[deleted_at] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_vehicles_owner_id",
                schema: "dbo",
                table: "vehicles",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_vehicles_vehicle_identity_id",
                schema: "dbo",
                table: "vehicles",
                column: "vehicle_identity_id",
                unique: true,
                filter: "[deleted_at] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_action_tokens",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "account_status_history",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "booking_cancellations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "booking_reservations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "booking_status_history",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "cancellation_settlements",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "exception_reports",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "identity_documents",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "owner_applications",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "owner_settlement_entries",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "payment_applications",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "payment_audit_history",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "promotion_redemption_history",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "promotion_vehicles",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "refund_attempts",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "rental_quotes",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "review_history",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_documents",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_images",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_listing_history",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_ownership_history",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_safety_blocks",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_unavailable_periods",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "owner_settlements",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "promotion_redemptions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "refunds",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_review_replies",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "booking_exceptions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicles",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "payment_transactions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_reviews",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "vehicle_identities",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "payment_sessions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "bookings",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "payments",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "promotions",
                schema: "dbo");
        }
    }
}
