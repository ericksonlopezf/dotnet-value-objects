// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.ValueObjects.Fiscal.DominicanRepublic;

/// <summary>
/// Specifies the DGII taxpayer classification for Dominican Republic fiscal reporting purposes,
/// determining applicable fiscal obligations and permitted document types.
/// </summary>
public enum DgiiClassification
{
    /// <summary>Legal entity with RNC (Persona Jurídica).</summary>
    LegalEntity = 1,

    /// <summary>Individual with Cédula (Persona Física).</summary>
    PhysicalPerson = 2,

    /// <summary>Government entity (exempt from ITBIS).</summary>
    Government = 3,

    /// <summary>Special taxation regime (Zona Franca, PROINDUSTRIA).</summary>
    SpecialRegimes = 4,

    /// <summary>Informal taxpayer (without RNC, informal suppliers).</summary>
    InformalTaxpayer = 5
}
