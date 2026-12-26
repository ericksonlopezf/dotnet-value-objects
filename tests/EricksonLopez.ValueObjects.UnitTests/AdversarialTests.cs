// Copyright © Erickson Lopez. MIT License.
using System;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using AwesomeAssertions;
using EricksonLopez.ValueObjects;
using EricksonLopez.ValueObjects.Serialization.Json;
using Xunit;

namespace EricksonLopez.ValueObjects.UnitTests;

public class AdversarialTests
{
    [Fact]
    public void StructDefault_BypassesMoneyInvariants()
    {
        // Attack 1: default(T) on readonly record struct
        var defaultMoney = default(Money);

        // Verification: The currency is null/uninitialized, which is an invalid domain state.
        Assert.False(defaultMoney.IsInitialized);
        Assert.True(string.IsNullOrEmpty(defaultMoney.Currency.Value));
        Assert.Equal(0m, defaultMoney.Amount);

        // Attempting to do arithmetic on this invalid state throws DomainException
        var validMoney = Money.Create(100, CurrencyCode.USD).Value;

        Assert.Throws<DomainException>(() => _ = defaultMoney + validMoney);
    }

    [Fact]
    public void Reflection_CanBypassStringValueObjectInvariants()
    {
        // Attack 2: Reflection on record class
        var codeResult = CustomerCode.Create("CUST-123");
        Assert.True(codeResult.IsSuccess);

        var code = codeResult.Value;

        // Forcefully mutate the underlying compiler-generated backing field using Reflection
        var fieldInfo = typeof(SingleValueObject<CustomerCode, string>).GetField("<Value>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        if (fieldInfo != null)
        {
            fieldInfo.SetValue(code, "invalid code !!");
        }

        // The property getter will now return the invalid state
        var mutatedValue = code.Value;
        Assert.Equal("invalid code !!", mutatedValue);
    }

    [Fact]
    public void NullAttacks_ShouldBeCaught()
    {
        // Attempt to create string value object with null
        Assert.Throws<ArgumentNullException>(() =>
        {
            // We use reflection to invoke the constructor inherited from StringValueObject
            var ctor = typeof(CustomerCode).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)[0];
            try
            {
                ctor!.Invoke(new object[] { null! });
            }
            catch (TargetInvocationException ex)
            {
                throw ex.InnerException!;
            }
        });
    }

    [Fact]
    public void Serialization_DeserializingInvalidState_Fails()
    {
        // Attempt to deserialize invalid state bypassing Create()
        var json = "{\"Value\": \"not-an-email\"}";

        // When using System.Text.Json without custom converters, it cannot populate private read-only state.
        var options = JsonSerializerOptions.Default;
        var email = JsonSerializer.Deserialize<Email>(json, options);
        Assert.Equal(string.Empty, email.Value);
        Assert.False(email.IsInitialized);
    }

    [Fact]
    public void Adversarial_ZeroWidthSpace_InEmail_Fails()
    {
        // Zero-width space injected into email address must fail RFC/invariant validation
        var result = Email.Create("user\u200b@domain.com");
        Assert.True(result.IsFailure);
        Assert.Equal("Email.InvalidFormat", result.Error.Code);

        // Also test zero-width space in domain part
        var resultDomain = Email.Create("user@dom\u200bain.com");
        Assert.True(resultDomain.IsFailure);
        Assert.Equal("Email.InvalidFormat", resultDomain.Error.Code);
    }

    [Fact]
    public void Adversarial_TurkishCulture_DoesNotCorruptAsciiInvariants()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            var turkish = new CultureInfo("tr-TR");
            CultureInfo.CurrentCulture = turkish;
            CultureInfo.CurrentUICulture = turkish;

            // 1. Email lowercase normalization under Turkish culture
            var emailRes = Email.Create("USER@EXAMPLE.COM");
            Assert.True(emailRes.IsSuccess);
            Assert.Equal("user@example.com", emailRes.Value.Value);

            // 2. CurrencyCode uppercase normalization under Turkish culture
            var currRes = CurrencyCode.Create("usd");
            Assert.True(currRes.IsSuccess);
            Assert.Equal("USD", currRes.Value.Value);

            // 3. StringPipeline.NormalizeTrimUpper with 'i'
            var upper = StringPipeline.NormalizeTrimUpper("  identifier  ");
            Assert.Equal("IDENTIFIER", upper);
            Assert.DoesNotContain('\u0130', upper); // Must not contain Turkish dotted capital 'İ'
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void Adversarial_Deserialization_WithInvalidValue_DoesNotBypassInvariants()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new ValueObjectJsonConverterFactory());

        // Attack 1: Direct invalid string token
        var invalidStringJson = "\"not-an-email\"";
        Action actString = () => JsonSerializer.Deserialize<Email>(invalidStringJson, options);
        actString.Should().Throw<JsonException>()
            .WithMessage("*Invalid email format*");

        // Attack 2: Object injection attempt
        var invalidObjectJson = "{\"Value\": \"not-an-email\"}";
        Action actObject = () => JsonSerializer.Deserialize<Email>(invalidObjectJson, options);
        actObject.Should().Throw<JsonException>();
    }
}
