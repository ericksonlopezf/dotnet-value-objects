// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Defines the DGII Formato 607 income classification types (Norma General 07-2018).
/// </summary>
public enum DgiiIncomeType
{
    /// <summary>01 - Operational Income (Ingresos por Operaciones / No Financieros).</summary>
    Operational = 1,

    /// <summary>02 - Financial Income (Ingresos Financieros).</summary>
    Financial = 2,

    /// <summary>03 - Extraordinary Income (Ingresos Extraordinarios).</summary>
    Extraordinary = 3,

    /// <summary>04 - Leasing Income (Ingresos por Arrendamientos).</summary>
    Leasing = 4,

    /// <summary>05 - Depreciable Asset Sale Income (Ingresos por Venta de Activos Depreciables).</summary>
    DepreciableAssetSale = 5,

    /// <summary>06 - Other Income (Otros Ingresos).</summary>
    Other = 6
}
