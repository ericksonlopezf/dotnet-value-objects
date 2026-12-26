// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Defines the DGII official payment method codes for Formato 606 and 607 (Norma General 07-2018).
/// </summary>
public enum DgiiPaymentMethod
{
    /// <summary>01 - Cash (Efectivo).</summary>
    Cash = 1,

    /// <summary>02 - Check or Bank Transfer (Cheque / Transferencia / Depósito).</summary>
    CheckOrTransfer = 2,

    /// <summary>03 - Credit or Debit Card (Tarjeta de Débito / Crédito).</summary>
    CreditOrDebitCard = 3,

    /// <summary>04 - Credit (A Crédito / Cuentas por Cobrar).</summary>
    Credit = 4,

    /// <summary>05 - Barter or Exchange (Permuta).</summary>
    Barter = 5,

    /// <summary>06 - Credit Note (Nota de Crédito).</summary>
    CreditNote = 6,

    /// <summary>07 - Mixed Payments (Mixto).</summary>
    Mixed = 7
}
