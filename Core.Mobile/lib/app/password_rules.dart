import 'package:gymhive/l10n/generated/app_localizations.dart';

/// Shortest password the app asks for before the API has the last word.
/// The real rules come from the API's PasswordPolicy (12 by default).
const passwordMinLength = 12;

/// A rule of the server's password policy that a new password broke.
enum PasswordRule {
  tooShort,
  tooLong,
  uppercase,
  lowercase,
  digit,
  special,
  unchanged,
}

const _codes = {
  'Password.TooShort': PasswordRule.tooShort,
  'Password.TooLong': PasswordRule.tooLong,
  'Password.NoUppercase': PasswordRule.uppercase,
  'Password.NoLowercase': PasswordRule.lowercase,
  'Password.NoDigit': PasswordRule.digit,
  'Password.NoSpecial': PasswordRule.special,
  'Auth.PasswordUnchanged': PasswordRule.unchanged,
};

/// The rules named by a 422 answer. Each field message of the server starts with its code (`Password.NoDigit: ...`).
/// Only the code is read: the text is English.
Set<PasswordRule> brokenPasswordRules(
  Map<String, List<String>> fieldErrors,
) => {
  for (final messages in fieldErrors.values)
    for (final message in messages) ?_codes[message.split(':').first.trim()],
};

/// The server's refusal of a new password, one line per broken rule.
String passwordRulesText(AppLocalizations l10n, Set<PasswordRule> rules) => [
  for (final rule in PasswordRule.values)
    if (rules.contains(rule))
      switch (rule) {
        PasswordRule.tooShort => l10n.validationPasswordMin(passwordMinLength),
        PasswordRule.tooLong => l10n.passwordTooLong,
        PasswordRule.uppercase => l10n.passwordNeedsUppercase,
        PasswordRule.lowercase => l10n.passwordNeedsLowercase,
        PasswordRule.digit => l10n.passwordNeedsDigit,
        PasswordRule.special => l10n.passwordNeedsSpecial,
        PasswordRule.unchanged => l10n.passwordUnchanged,
      },
].join('\n');
