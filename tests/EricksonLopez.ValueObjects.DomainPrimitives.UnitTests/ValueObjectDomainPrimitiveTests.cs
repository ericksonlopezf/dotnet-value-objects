// Copyright © Erickson Lopez. MIT License.
using System;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.DomainPrimitives.Validation;
using EricksonLopez.Result;
using Xunit;

namespace EricksonLopez.ValueObjects.DomainPrimitives.UnitTests;

public sealed class ValueObjectDomainPrimitiveTests
{
    private sealed record TestCustomerCode(string Value) : SingleValueObject<TestCustomerCode, string>(Value)
    {
        public static Result<TestCustomerCode> CreateValidated(string value) =>
            string.IsNullOrWhiteSpace(value) || value.Length < 4
                ? Result<TestCustomerCode>.Failure(Error.Validation("TestCustomerCode.TooShort", "Code must be at least 4 characters."))
                : Result<TestCustomerCode>.Success(new TestCustomerCode(value));
    }

    private readonly record struct TestStructCode : IValueObject<TestStructCode>
    {
        public string Value { get; }
        public bool IsInitialized { get; }

        public TestStructCode(string value)
        {
            Value = value;
            IsInitialized = true;
        }
    }

    private readonly struct MockPrimitive : IDomainPrimitive<MockPrimitive, string>
    {
        public string Value { get; }
        public bool IsDefault => Value is null;
        public static string PrimitiveName => "MockPrimitive";

        public MockPrimitive(string value) => Value = value;

        public static MockPrimitive Create(string value) =>
            TryCreate(value, out var res, out var err) ? res : throw new InvalidOperationException(err.Message);

        public static bool TryCreate(string value, out MockPrimitive result, out PrimitiveError validationError)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length < 3)
            {
                result = default;
                validationError = PrimitiveError.Create("CODE_INVALID", "Code must be at least 3 characters.");
                return false;
            }

            result = new MockPrimitive(value);
            validationError = PrimitiveError.None;
            return true;
        }
    }

    private readonly struct MockPrimitiveSilentFailure : IDomainPrimitive<MockPrimitiveSilentFailure, string>
    {
        public string Value { get; }
        public bool IsDefault => Value is null;
        public static string PrimitiveName => "MockPrimitiveSilentFailure";

        public MockPrimitiveSilentFailure(string value) => Value = value;

        public static MockPrimitiveSilentFailure Create(string value) =>
            TryCreate(value, out var res, out var err) ? res : throw new InvalidOperationException(err.Message);

        public static bool TryCreate(string value, out MockPrimitiveSilentFailure result, out PrimitiveError validationError)
        {
            result = default;
            validationError = PrimitiveError.None;
            return false;
        }
    }

    private readonly struct MockStrongId : IStrongId<MockStrongId, string>
    {
        public string Value { get; }
        public bool IsDefault => Value is null;
        public static string PrimitiveName => "MockStrongId";
        public static MockStrongId Empty => new(string.Empty);

        public MockStrongId(string value) => Value = value;

        public static MockStrongId Create() => new(Guid.NewGuid().ToString("N"));

        public static MockStrongId Create(string value) =>
            TryCreate(value, out var res, out var err) ? res : throw new InvalidOperationException(err.Message);

        public static bool TryCreate(string value, out MockStrongId result, out PrimitiveError validationError)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                result = default;
                validationError = PrimitiveError.Create("ID_EMPTY", "ID cannot be empty.");
                return false;
            }

            result = new MockStrongId(value);
            validationError = PrimitiveError.None;
            return true;
        }
    }

    private readonly struct MockStrongIdSilentFailure : IStrongId<MockStrongIdSilentFailure, string>
    {
        public string Value { get; }
        public bool IsDefault => Value is null;
        public static string PrimitiveName => "MockStrongIdSilentFailure";
        public static MockStrongIdSilentFailure Empty => new(string.Empty);

        public MockStrongIdSilentFailure(string value) => Value = value;

        public static MockStrongIdSilentFailure Create() => new(Guid.NewGuid().ToString("N"));

        public static MockStrongIdSilentFailure Create(string value) =>
            TryCreate(value, out var res, out var err) ? res : throw new InvalidOperationException(err.Message);

        public static bool TryCreate(string value, out MockStrongIdSilentFailure result, out PrimitiveError validationError)
        {
            result = default;
            validationError = PrimitiveError.None;
            return false;
        }
    }

    [Fact]
    public void PrimitiveError_ToError_WhenValidError_ConvertsCorrectly()
    {
        var primErr = PrimitiveError.Create("ERR_CODE", "Error description");
        var error = primErr.ToError();

        error.Should().NotBeNull();
        error!.Code.Should().Be("ERR_CODE");
        error.Description.Should().Be("Error description");
        error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(ErrorType.Failure)]
    [InlineData(ErrorType.Validation)]
    [InlineData(ErrorType.NotFound)]
    [InlineData(ErrorType.Conflict)]
    [InlineData(ErrorType.Unauthorized)]
    [InlineData(ErrorType.Forbidden)]
    [InlineData(ErrorType.Unavailable)]
    [InlineData(ErrorType.Unexpected)]
    [InlineData(ErrorType.Domain)]
    [InlineData(ErrorType.Infrastructure)]
    [InlineData(ErrorType.Custom)]
    public void PrimitiveError_ToError_WithExplicitErrorType_PreservesRequestedErrorType(ErrorType expectedType)
    {
        var primErr = PrimitiveError.Create("ERR_TYPED", "Typed error description");
        var error = primErr.ToError(expectedType);

        error.Should().NotBeNull();
        error!.Code.Should().Be("ERR_TYPED");
        error.Description.Should().Be("Typed error description");
        error.Type.Should().Be(expectedType);
    }

    [Fact]
    public void PrimitiveError_ToError_WithExplicitErrorType_WhenNoneOrWhitespaceCode_ReturnsNull()
    {
        PrimitiveError.None.ToError(ErrorType.NotFound).Should().BeNull();
        new PrimitiveError("   ", "   ").ToError(ErrorType.Conflict).Should().BeNull();
        (PrimitiveError.Create("OK", "Whitespace code") with { Code = "   " }).ToError(ErrorType.Domain).Should().BeNull();
    }

    [Fact]
    public void PrimitiveError_ToError_WhenMessageIsNullOrWhitespace_UsesFallbackMessage()
    {
        var primErrNull = new PrimitiveError("ERR_CODE", null);
        var errorNull = primErrNull.ToError(ErrorType.NotFound);

        errorNull.Should().NotBeNull();
        errorNull!.Code.Should().Be("ERR_CODE");
        errorNull.Description.Should().Be("A domain primitive validation error occurred.");
        errorNull.Type.Should().Be(ErrorType.NotFound);

        var primErrWhitespace = new PrimitiveError("ERR_CODE", "   ");
        var errorWhitespace = primErrWhitespace.ToError();
        errorWhitespace.Should().NotBeNull();
        errorWhitespace!.Description.Should().Be("A domain primitive validation error occurred.");
    }

    [Fact]
    public void PrimitiveError_ToError_WhenCodeIsNull_ReturnsNull()
    {
        var primErr = new PrimitiveError(null, null);
        var error = primErr.ToError();

        error.Should().BeNull();

        var whitespaceWith = PrimitiveError.None with { Message = "   " };
        whitespaceWith.ToError().Should().BeNull();

        var messageOnlyWith = PrimitiveError.None with { Message = "Error description" };
        var promotedFromWith = messageOnlyWith.ToError();
        promotedFromWith.Should().NotBeNull();
        promotedFromWith!.Code.Should().Be("VALIDATION_ERROR");
        promotedFromWith.Description.Should().Be("Error description");

        var autoCoded = new PrimitiveError(null, "Error description");
        var promoted = autoCoded.ToError();
        promoted.Should().NotBeNull();
        promoted!.Code.Should().Be("VALIDATION_ERROR");
        promoted.Description.Should().Be("Error description");
    }

    [Fact]
    public void PrimitiveError_None_ToError_ReturnsNull()
    {
        var primErr = PrimitiveError.None;
        var error = primErr.ToError();

        error.Should().BeNull();
    }

    [Fact]
    public void Error_ToPrimitiveError_WhenValidError_ConvertsCorrectly()
    {
        var error = Error.Validation("ERR_CODE", "Error description");
        var primErr = error.ToPrimitiveError();

        primErr.IsError.Should().BeTrue();
        primErr.Code.Should().Be("ERR_CODE");
        primErr.Message.Should().Be("Error description");
    }

    [Fact]
    public void Error_Null_ToPrimitiveError_ReturnsNone()
    {
        var primErr = ((Error?)null).ToPrimitiveError();

        primErr.IsError.Should().BeFalse();
        primErr.Should().Be(PrimitiveError.None);
    }

    [Fact]
    public void ToDomainPrimitive_WhenValid_ReturnsSuccess()
    {
        var vo = new TestCustomerCode("CUST-123");
        var result = vo.ToDomainPrimitive<TestCustomerCode, string, MockPrimitive>();

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("CUST-123");
    }

    [Fact]
    public void ToDomainPrimitive_WhenInvalid_ReturnsFailure()
    {
        var vo = new TestCustomerCode("AB");
        var result = vo.ToDomainPrimitive<TestCustomerCode, string, MockPrimitive>();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("CODE_INVALID");
    }

    [Fact]
    public void ToDomainPrimitive_WhenValueObjectIsNull_ThrowsArgumentNullException()
    {
        TestCustomerCode? vo = null;
        var act = () => vo!.ToDomainPrimitive<TestCustomerCode, string, MockPrimitive>();

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ToDomainPrimitive_WhenPrimitiveFailsWithNoneError_ReturnsDefaultValidationError()
    {
        var vo = new TestCustomerCode("TEST");
        var result = vo.ToDomainPrimitive<TestCustomerCode, string, MockPrimitiveSilentFailure>();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DomainPrimitive.Invalid");
        result.Error.Description.Should().Be("Invalid domain primitive value.");
    }

    [Fact]
    public void StructVo_ToDomainPrimitive_CoversAllBranches()
    {
        var email = Email.Create("architect@enterprise.com").Value;
        var validResult = email.ToDomainPrimitive<Email, string, MockPrimitive>(static e => e.Value);
        validResult.IsSuccess.Should().BeTrue();
        validResult.Value.Value.Should().Be("architect@enterprise.com");

        var shortStruct = new TestStructCode("AB");
        var invalidResult = shortStruct.ToDomainPrimitive<TestStructCode, string, MockPrimitive>(static s => s.Value);
        invalidResult.IsFailure.Should().BeTrue();
        invalidResult.Error.Code.Should().Be("CODE_INVALID");

        var silentFailure = shortStruct.ToDomainPrimitive<TestStructCode, string, MockPrimitiveSilentFailure>(static s => s.Value);
        silentFailure.IsFailure.Should().BeTrue();
        silentFailure.Error.Code.Should().Be("DomainPrimitive.Invalid");

        Email uninitialized = default;
        var uninitResult = uninitialized.ToDomainPrimitive<Email, string, MockPrimitive>(static e => e.Value);
        uninitResult.IsFailure.Should().BeTrue();
        uninitResult.Error.Code.Should().Be("ValueObject.Uninitialized");
        uninitResult.Error.Description.Should().Be("Cannot convert an uninitialized 'Email' value object.");

        Action actNullSelector = () => email.ToDomainPrimitive<Email, string, MockPrimitive>(null!);
        actNullSelector.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ToStrongId_WhenValid_ReturnsSuccess()
    {
        var vo = new TestCustomerCode("ID-999");
        var result = vo.ToStrongId<TestCustomerCode, string, MockStrongId>();

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("ID-999");
    }

    [Fact]
    public void ToStrongId_WhenInvalid_ReturnsFailure()
    {
        var vo = new TestCustomerCode("");
        var result = vo.ToStrongId<TestCustomerCode, string, MockStrongId>();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ID_EMPTY");
    }

    [Fact]
    public void ToStrongId_WhenValueObjectIsNull_ThrowsArgumentNullException()
    {
        TestCustomerCode? vo = null;
        var act = () => vo!.ToStrongId<TestCustomerCode, string, MockStrongId>();

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ToStrongId_WhenStrongIdFailsWithNoneError_ReturnsDefaultValidationError()
    {
        var vo = new TestCustomerCode("TEST");
        var result = vo.ToStrongId<TestCustomerCode, string, MockStrongIdSilentFailure>();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("StrongId.Invalid");
        result.Error.Description.Should().Be("Invalid strong ID value.");
    }

    [Fact]
    public void StructVo_ToStrongId_CoversAllBranches()
    {
        var validStruct = new TestStructCode("STR-ID-01");
        var validResult = validStruct.ToStrongId<TestStructCode, string, MockStrongId>(static s => s.Value);
        validResult.IsSuccess.Should().BeTrue();
        validResult.Value.Value.Should().Be("STR-ID-01");

        var emptyStruct = new TestStructCode("   ");
        var invalidResult = emptyStruct.ToStrongId<TestStructCode, string, MockStrongId>(static s => s.Value);
        invalidResult.IsFailure.Should().BeTrue();
        invalidResult.Error.Code.Should().Be("ID_EMPTY");

        var silentFailure = validStruct.ToStrongId<TestStructCode, string, MockStrongIdSilentFailure>(static s => s.Value);
        silentFailure.IsFailure.Should().BeTrue();
        silentFailure.Error.Code.Should().Be("StrongId.Invalid");
        silentFailure.Error.Description.Should().Be("Invalid strong ID value.");

        TestStructCode uninitialized = default;
        var uninitResult = uninitialized.ToStrongId<TestStructCode, string, MockStrongId>(static s => s.Value);
        uninitResult.IsFailure.Should().BeTrue();
        uninitResult.Error.Code.Should().Be("ValueObject.Uninitialized");
        uninitResult.Error.Description.Should().Be("Cannot convert an uninitialized 'TestStructCode' value object.");

        Action actNullSelector = () => validStruct.ToStrongId<TestStructCode, string, MockStrongId>(null!);
        actNullSelector.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void DomainPrimitive_ToValueObject_CoversAllBranches()
    {
        var primitive = MockPrimitive.Create("CUST-777");
        var voResult = primitive.ToValueObject(TestCustomerCode.CreateValidated);
        voResult.IsSuccess.Should().BeTrue();
        voResult.Value.Value.Should().Be("CUST-777");

        var shortPrimitive = MockPrimitive.Create("ABC");
        var failedVoResult = shortPrimitive.ToValueObject(TestCustomerCode.CreateValidated);
        failedVoResult.IsFailure.Should().BeTrue();
        failedVoResult.Error.Code.Should().Be("TestCustomerCode.TooShort");

        MockPrimitive defaultPrimitive = default;
        var defaultResult = defaultPrimitive.ToValueObject(TestCustomerCode.CreateValidated);
        defaultResult.IsFailure.Should().BeTrue();
        defaultResult.Error.Code.Should().Be("DomainPrimitive.Uninitialized");
        defaultResult.Error.Description.Should().Be("Cannot convert an uninitialized 'MockPrimitive' domain primitive.");

        IDomainPrimitive<MockPrimitive, string>? nullPrimitive = null;
        Action actNullPrim = () => nullPrimitive!.ToValueObject(TestCustomerCode.CreateValidated);
        actNullPrim.Should().Throw<ArgumentNullException>();

        Action actNullFactory = () => primitive.ToValueObject<MockPrimitive, string, TestCustomerCode>(null!);
        actNullFactory.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void DomainPrimitive_FromDomainPrimitive_ZeroBoxing_CoversAllBranches()
    {
        var primitive = MockPrimitive.Create("CUST-888");
        var voResult = primitive.FromDomainPrimitive<MockPrimitive, string, TestCustomerCode>(TestCustomerCode.CreateValidated);
        voResult.IsSuccess.Should().BeTrue();
        voResult.Value.Value.Should().Be("CUST-888");

        var shortPrimitive = MockPrimitive.Create("ABC");
        var failedVoResult = shortPrimitive.FromDomainPrimitive<MockPrimitive, string, TestCustomerCode>(TestCustomerCode.CreateValidated);
        failedVoResult.IsFailure.Should().BeTrue();
        failedVoResult.Error.Code.Should().Be("TestCustomerCode.TooShort");

        MockPrimitive defaultPrimitive = default;
        var defaultResult = defaultPrimitive.FromDomainPrimitive<MockPrimitive, string, TestCustomerCode>(TestCustomerCode.CreateValidated);
        defaultResult.IsFailure.Should().BeTrue();
        defaultResult.Error.Code.Should().Be("DomainPrimitive.Uninitialized");
        defaultResult.Error.Description.Should().Be("Cannot convert an uninitialized 'MockPrimitive' domain primitive.");

        Action actNullFactory = () => primitive.FromDomainPrimitive<MockPrimitive, string, TestCustomerCode>(null!);
        actNullFactory.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void StrongId_ToValueObject_CoversAllBranches()
    {
        var strongId = MockStrongId.Create("ORDER-9000");
        var voResult = strongId.ToValueObject(TestCustomerCode.CreateValidated);
        voResult.IsSuccess.Should().BeTrue();
        voResult.Value.Value.Should().Be("ORDER-9000");

        var shortStrongId = MockStrongId.Create("A");
        var failedVoResult = shortStrongId.ToValueObject(TestCustomerCode.CreateValidated);
        failedVoResult.IsFailure.Should().BeTrue();
        failedVoResult.Error.Code.Should().Be("TestCustomerCode.TooShort");

        MockStrongId defaultStrongId = default;
        var defaultResult = defaultStrongId.ToValueObject(TestCustomerCode.CreateValidated);
        defaultResult.IsFailure.Should().BeTrue();
        defaultResult.Error.Code.Should().Be("StrongId.Uninitialized");
        defaultResult.Error.Description.Should().Be("Cannot convert an uninitialized 'MockStrongId' strong ID.");

        IStrongId<MockStrongId, string>? nullStrongId = null;
        Action actNullStrongId = () => nullStrongId!.ToValueObject(TestCustomerCode.CreateValidated);
        actNullStrongId.Should().Throw<ArgumentNullException>();

        Action actNullFactory = () => strongId.ToValueObject<MockStrongId, string, TestCustomerCode>(null!);
        actNullFactory.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void StrongId_FromStrongId_ZeroBoxing_CoversAllBranches()
    {
        var strongId = MockStrongId.Create("ORDER-9001");
        var voResult = strongId.FromStrongId<MockStrongId, string, TestCustomerCode>(TestCustomerCode.CreateValidated);
        voResult.IsSuccess.Should().BeTrue();
        voResult.Value.Value.Should().Be("ORDER-9001");

        var shortStrongId = MockStrongId.Create("A");
        var failedVoResult = shortStrongId.FromStrongId<MockStrongId, string, TestCustomerCode>(TestCustomerCode.CreateValidated);
        failedVoResult.IsFailure.Should().BeTrue();
        failedVoResult.Error.Code.Should().Be("TestCustomerCode.TooShort");

        MockStrongId defaultStrongId = default;
        var defaultResult = defaultStrongId.FromStrongId<MockStrongId, string, TestCustomerCode>(TestCustomerCode.CreateValidated);
        defaultResult.IsFailure.Should().BeTrue();
        defaultResult.Error.Code.Should().Be("StrongId.Uninitialized");
        defaultResult.Error.Description.Should().Be("Cannot convert an uninitialized 'MockStrongId' strong ID.");

        Action actNullFactory = () => strongId.FromStrongId<MockStrongId, string, TestCustomerCode>(null!);
        actNullFactory.Should().Throw<ArgumentNullException>();
    }
}
