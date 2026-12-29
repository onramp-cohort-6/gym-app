import 'package:flutter/widgets.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';

/// The member-facing texts of `docs/gym/error-codes.md`, per language and code.
const _catalog = {
  'en': {
    'Gym.InvalidJoinCode': "Invalid or inactive join code. Ask your gym's front desk for an updated join code.",
    'Booking.SessionFull': 'This session is full. Pick another slot.',
    'CheckIn.TooFar': "You seem to be outside the gym's check-in area. Move closer to the entrance and scan again.",
    'Challenge.NotActive': 'This challenge is not active.',
    'Shop.OutOfStock': 'This item is out of stock.',
    'Comment.ReplyTooDeep':
        "You can't reply to a reply. Reply to the main comment.",
    'Partner.RequestPending':
        'There is already a pending request with this member.',
    'Report.AlreadyReported': 'You already reported this.',
    'Assistant.RateLimited': 'Try again in a minute.',
    'JoinRequest.EmailNotVerified':
        'Verify your email before sending a request.',
    'JoinRequest.Unavailable':
        "You can't send a request to this gym right now.",
    'JoinRequest.TooSoon':
        'You can ask this gym again 7 days after it declined your request.',
    'JoinRequest.TooManyOpen': 'You already have 3 waiting requests. Cancel one before sending another.',
    'JoinRequest.RateLimited': 'Too many requests. Try again later.',
    'JoinRequest.NotFound': 'This request was not found.',
    'JoinRequest.NotPending': 'This request is no longer waiting.',
    'Auth.InvalidVerificationCode':
        'That code is wrong or has expired. Ask for a new one.',
  },
  'ar': {
    'Gym.InvalidJoinCode': 'رمز الانضمام غير صالح أو غير مفعّل. اطلب من مكتب الاستقبال في ناديك رمزًا محدّثًا.',
    'Booking.SessionFull': 'هذه الجلسة مكتملة. اختر وقتًا آخر.',
    'CheckIn.TooFar': 'يبدو أنك خارج منطقة تسجيل الحضور في النادي. اقترب من المدخل ثم امسح الرمز مرة أخرى.',
    'Challenge.NotActive': 'هذا التحدي غير نشط.',
    'Shop.OutOfStock': 'نفدت كمية هذا المنتج.',
    'Comment.ReplyTooDeep':
        'لا يمكنك الرد على رد. أضف ردك على التعليق الأساسي.',
    'Partner.RequestPending': 'يوجد طلب معلّق مع هذا العضو.',
    'Report.AlreadyReported': 'لقد أبلغت عن هذا من قبل.',
    'Assistant.RateLimited': 'حاول مرة أخرى بعد دقيقة.',
    'JoinRequest.EmailNotVerified':
        'تحقّق من بريدك الإلكتروني قبل إرسال الطلب.',
    'JoinRequest.Unavailable': 'لا يمكنك إرسال طلب إلى هذا النادي حالياً.',
    'JoinRequest.TooSoon':
        'يمكنك إرسال طلب جديد إلى هذا النادي بعد 7 أيام من رفض طلبك.',
    'JoinRequest.TooManyOpen':
        'لديك 3 طلبات قيد الانتظار. ألغِ أحدها قبل إرسال طلب جديد.',
    'JoinRequest.RateLimited': 'طلبات كثيرة جداً. حاول مرة أخرى لاحقاً.',
    'JoinRequest.NotFound': 'لم يتم العثور على هذا الطلب.',
    'JoinRequest.NotPending': 'لم يعد هذا الطلب قيد الانتظار.',
    'Auth.InvalidVerificationCode':
        'الرمز غير صحيح أو انتهت صلاحيته. اطلب رمزاً جديداً.',
  },
};

const _general = {
  'en': 'Please try again in a moment.',
  'ar': 'يرجى المحاولة مرة أخرى بعد قليل.',
};

const _offline = {
  'en': 'Check your connection and try again.',
  'ar': 'تحقق من اتصالك ثم حاول مرة أخرى.',
};

ApiException _response({String? code}) => ApiException(
  kind: ApiFailureKind.response,
  status: 409,
  code: code,
  message: 'English server message',
);

/// API errors shown in the app's language (S0.10).
void main() {
  for (final MapEntry(key: language, value: texts) in _catalog.entries) {
    group('apiErrorMessage in $language', () {
      late AppLocalizations l10n;

      setUpAll(() async {
        l10n = await AppLocalizations.delegate.load(Locale(language));
      });

      for (final MapEntry(key: code, value: text) in texts.entries) {
        test('$code gives its catalog text', () {
          expect(apiErrorMessage(l10n, _response(code: code)), text);
        });
      }

      test('an unknown code gives the general error', () {
        expect(
          apiErrorMessage(l10n, _response(code: 'Gym.SomethingNew')),
          _general[language],
        );
      });

      test('a missing code gives the general error', () {
        expect(apiErrorMessage(l10n, _response()), _general[language]);
      });

      test('no connection gives the offline text', () {
        expect(
          apiErrorMessage(
            l10n,
            const ApiException(kind: ApiFailureKind.network),
          ),
          _offline[language],
        );
      });

      test('another kind of error gives the general error', () {
        expect(
          apiErrorMessage(l10n, StateError('not an API error')),
          _general[language],
        );
      });
    });
  }
}
