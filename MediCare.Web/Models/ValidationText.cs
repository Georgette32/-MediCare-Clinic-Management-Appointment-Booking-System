namespace MediCare.Web.Models;

/// <summary>
/// The framework's own default validation texts, written out so each can be translated by its English text.
/// They match what the attributes say when no ErrorMessage is given, so English pages do not change.
/// </summary>
public static class ValidationText
{
    public const string Required = "The {0} field is required.";
    public const string MaxLength = "The field {0} must be a string with a maximum length of {1}.";
    public const string MinLength = "The field {0} must be a string or array type with a minimum length of '{1}'.";
    public const string Compare = "'{0}' and '{1}' do not match.";
    public const string Email = "The {0} field is not a valid e-mail address.";
}
