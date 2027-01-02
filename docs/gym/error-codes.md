# Error codes (S0.10)

## Format

- `Module.Reason`, both parts PascalCase, exactly one dot. Example: `CheckIn.TooFar`.
- The first part is the resource (`Booking`, `Session`, `Shop`), not the module number (M3). One module can use several.
- The reason says what is wrong, not what to do: `OutOfStock`, not `PickAnotherItem`.
- A released code is never renamed or reused with another meaning, because the apps match on it.
- Starter codes (`Auth.*`, `Users.*`, `Workspace.*` and others) keep their names.

## HTTP status

The status list is in the "Error codes" bullet of the [API contract](api-contract.md#conventions). Tenancy rule: an id from another gym is always 404, never 403.

## Who shows what

- `code` is for the apps. `message` is English, for logs and developers.
- The member app picks its Arabic or English text from `code`. An unknown or missing code shows the app's general error, never the API's `message`.
- The shared mobile helper for this is `apiErrorMessage` (`Core.Mobile/lib/app/api_error_messages.dart`). The dashboard still shows the API's `message` today.

## Adding a code

- The PR that adds a code also adds its row here and lists the code on its route in [`api-contract.md`](api-contract.md).
- A code a member can see also needs its text in both `.arb` files (`app_en.arb`, `app_ar.arb`), in the PR that builds the screen.
- Reuse an existing code when the meaning is the same.

## Catalog

One example per module to start. Each owner adds their codes in their own tickets.

| Code | Status | Module | Seen by | English | Arabic |
|---|---|---|---|---|---|
| `Gym.InvalidJoinCode` | 404 | M1 | Member | Invalid or inactive join code. Ask your gym's front desk for an updated join code. | رمز الانضمام غير صالح أو غير مفعّل. اطلب من مكتب الاستقبال في ناديك رمزًا محدّثًا. |
| `Gym.AlreadyMember` | 409 | M1 | Member | You are already a member of this gym. | أنت عضو في هذا النادي بالفعل. |
| `Gym.JoinNotAllowed` | 403 | M1 | Member | This account can't join a gym. | لا يمكن لهذا الحساب الانضمام إلى نادٍ. |
| `Gym.NotAGym` | 403 | M1 | Staff | This workspace is not a gym. | هذه المساحة ليست نادياً. |
| `Member.NotFound` | 404 | M1 | Staff | This person is not a member of this gym. | هذا الشخص ليس عضواً في هذا النادي. |
| `Member.NotPending` | 409 | M1 | Staff | This join request was already decided. | تم البت في طلب الانضمام هذا بالفعل. |
| `JoinRequests.StatusInvalid` | 422 | M1 | Staff | Status must be Pending or Rejected. | يجب أن تكون الحالة قيد الانتظار أو مرفوضة. |
| `Member.NotActive` | 409 | M1 | Staff | This person is not an active member of the gym. | هذا الشخص ليس عضواً نشطاً في النادي. |
| `Member.CannotRemove` | 403 | M1 | Staff | You cannot remove yourself, or a person of the same or a higher role. | لا يمكنك إزالة نفسك أو شخص بنفس دورك أو بدور أعلى. |
| `Workspace.NotAMember` | 404 | M1 | Member | You are not a member of this gym. | أنت لست عضواً في هذا النادي. |
| `Member.RemoveBusy` | 409 | M1 | Member, staff | The member is changing bookings right now. Try again. | يقوم العضو بتعديل حجوزاته الآن. حاول مرة أخرى. |
| `Workspace.SoleAdmin` | 409 | M1 | Staff | This is the gym's only admin. Promote someone else first. | هذا هو المسؤول الوحيد في النادي. عيّن مسؤولاً آخر أولاً. |
| `Directory.GymNotFound` | 404 | M1 | Member, visitor | This gym is not in the directory. | هذا النادي غير موجود في الدليل. |
| `Listing.Incomplete` | 422 | M1 | Staff | Add the city, street address and map location before listing the gym. | أضف المدينة والعنوان والموقع على الخريطة قبل إدراج النادي في الدليل. |
| `Listing.CityNotAllowed` | 422 | M1 | Staff | Choose a city from the list. | اختر مدينة من القائمة. |
| `Listing.AmenityNotAllowed` | 422 | M1 | Staff | Choose amenities from the list. | اختر المرافق من القائمة. |
| `Listing.InvalidHours` | 422 | M1 | Staff | Each opening range must end after it starts, at most 3 a day, without overlaps. | يجب أن تنتهي كل فترة عمل بعد وقت بدايتها، بحد أقصى 3 فترات في اليوم ومن دون تداخل. |
| `JoinRequest.EmailNotVerified` | 403 | M1 | Member | Verify your email before sending a request. | تحقّق من بريدك الإلكتروني قبل إرسال الطلب. |
| `JoinRequest.Unavailable` | 403 | M1 | Member | You can't send a request to this gym right now. | لا يمكنك إرسال طلب إلى هذا النادي حالياً. |
| `JoinRequest.TooSoon` | 409 | M1 | Member | You can ask this gym again 7 days after it declined your request. | يمكنك إرسال طلب جديد إلى هذا النادي بعد 7 أيام من رفض طلبك. |
| `JoinRequest.TooManyOpen` | 409 | M1 | Member | You already have 3 waiting requests. Cancel one before sending another. | لديك 3 طلبات قيد الانتظار. ألغِ أحدها قبل إرسال طلب جديد. |
| `JoinRequest.RateLimited` | 429 | M1 | Member | Too many requests. Try again later. | طلبات كثيرة جداً. حاول مرة أخرى لاحقاً. |
| `JoinRequest.NotFound` | 404 | M1 | Member | This request was not found. | لم يتم العثور على هذا الطلب. |
| `JoinRequest.NotPending` | 409 | M1 | Member | This request is no longer waiting. | لم يعد هذا الطلب قيد الانتظار. |
| `Auth.InvalidVerificationCode` | 401 | M1 | Member | That code is wrong or has expired. Ask for a new one. | الرمز غير صحيح أو انتهت صلاحيته. اطلب رمزاً جديداً. |
| `Email.ResendTooSoon` | 409 | M1 | Member | Wait a moment before asking for another code. | انتظر قليلاً قبل طلب رمز آخر. |
| `Email.TooManyCodes` | 409 | M1 | Member | Too many codes were requested. Try again later. | طُلبت رموز كثيرة. حاول مرة أخرى لاحقاً. |
| `Email.SendFailed` | 500 | M1 | Member | The email could not be sent. Try again later. | تعذّر إرسال الرسالة. حاول مرة أخرى لاحقاً. |
| `Email.NotSet` | 409 | M1 | Member | This account has no email address. Ask your gym's staff to add one. | لا يوجد بريد إلكتروني لهذا الحساب. اطلب من فريق النادي إضافته. |
| `Block.ActiveMember` | 409 | M1 | Staff | This person is an active member. Remove them before blocking. | هذا الشخص عضو نشط. أزِله من النادي قبل حظره. |
| `Block.NotAllowed` | 403 | M1 | Staff | You cannot block or unblock a person of the same or a higher role. | لا يمكنك حظر شخص له دور مماثل أو أعلى من دورك أو رفع الحظر عنه. |
| `Gym.SettingsNotFound` | 404 | M4 | Staff | This gym has no settings yet. | لا توجد إعدادات لهذا النادي بعد. |
| `Gym.TimeZoneRequired` | 422 | M4 | Member | This gym has no time zone yet, so this cannot be shown. Ask the gym to set one. | لم يحدد هذا النادي منطقة زمنية بعد، لذلك لا يمكن عرض هذا. اطلب من النادي تحديدها. |
| `Subscription.NotActive` | 409 | M2 | Staff | This subscription is not active. | هذا الاشتراك غير نشط. |
| `Service.NotFound` | 404 | M3 | Member, staff | This service is not available. | هذه الخدمة غير متاحة. |
| `Coach.HasFutureSessions` | 409 | M3 | Staff | This coach still has upcoming sessions. Change the coach or cancel the sessions first. | لا يمكن إزالة هذا المدرب لأن لديه جلسات قادمة. غيّر المدرب أو ألغِ الجلسات أولاً. |
| `Booking.SessionFull` | 409 | M3 | Member, staff | This session is full. Pick another slot. | هذه الجلسة مكتملة. اختر وقتًا آخر. |
| `Booking.AlreadyBooked` | 409 | M3 | Member | You already have a booking for this session. | لديك حجز لهذه الجلسة بالفعل. |
| `Session.NotBookable` | 409 | M3 | Member | This session cannot be booked. | لا يمكن حجز هذه الجلسة. |
| `Booking.NotAllowed` | 403 | M3 | Member | Only a member can book a session. | يمكن للأعضاء فقط حجز جلسة. |
| `Booking.InvalidStatusMove` | 409 | M3 | Staff | This booking cannot be moved to that status. | لا يمكن نقل هذا الحجز إلى هذه الحالة. |
| `Availability.NotAllowed` | 403 | M3 | Staff | You can't manage this coach's availability. | لا يمكنك إدارة أوقات دوام هذا المدرب. |
| `Availability.InvalidRange` | 422 | M3 | Staff | Each block must end after it starts. | يجب أن تنتهي كل فترة بعد وقت بدايتها. |
| `Availability.Overlap` | 422 | M3 | Staff | Blocks on the same day must not overlap. | يجب ألا تتداخل الفترات في اليوم نفسه. |
| `TimeOff.InvalidRange` | 422 | M3 | Staff | Time off must end after it starts. | يجب أن تنتهي الإجازة بعد وقت بدايتها. |
| `TimeOff.NotFound` | 404 | M3 | Staff | Time off not found. | لم يتم العثور على الإجازة. |
| `CheckIn.TooFar` | 422 | M4 | Member | You seem to be outside the gym's check-in area. Move closer to the entrance and scan again. | يبدو أنك خارج منطقة تسجيل الحضور في النادي. اقترب من المدخل ثم امسح الرمز مرة أخرى. |
| `CheckIn.QrInvalid` | 422 | M4 | Member | This is not your gym's current check-in code. Scan the QR code at the front desk. | هذا ليس رمز تسجيل الحضور الحالي لناديك. امسح رمز QR الموجود عند مكتب الاستقبال. |
| `CheckIn.LocationDenied` | 422 | M4 | Member | We need your location to confirm you are at the gym. No points were added. | نحتاج إلى موقعك لنتأكد من وجودك في النادي. لم تتم إضافة أي نقاط. |
| `CheckIn.AlreadyToday` | 409 | M4 | Member | You already checked in today. One check-in a day earns points. | لقد سجّلت حضورك اليوم. تسجيل حضور واحد في اليوم يمنحك النقاط. |
| `CheckIn.NotAllowed` | 403 | M4 | Member | Only a member can check in. | يمكن للأعضاء فقط تسجيل الحضور. |
| `Points.InsufficientBalance` | 409 | M4 | Member, staff | You don't have enough points for this. | ليس لديك نقاط كافية لهذا الإجراء. |
| `Points.InvalidAmount` | 422 | M4 | Staff | The number of points must be more than 0. | يجب أن يكون عدد النقاط أكبر من صفر. |
| `Points.IdempotencyKeyReused` | 409 | M4 | Staff | This request key was already used for something else. | تم استخدام مفتاح الطلب هذا لطلب آخر. |
| `Cursor.Invalid` | 422 | M4 | Developer | The cursor is not valid. Start again from the first page. | المؤشر غير صالح. ابدأ من الصفحة الأولى. |
| `Points.LevelsMissing` | 500 | M4 | Developer | The levels are not set up. | لم يتم إعداد المستويات. |
| `Challenge.NotActive` | 409 | M5 | Member | This challenge is not active. | هذا التحدي غير نشط. |
| `Shop.CategoryNameTaken` | 409 | M6 | Staff | A category with this name already exists. | يوجد قسم بهذا الاسم بالفعل. |
| `Shop.CategoryNotFound` | 404 | M6 | Staff | This category was not found. | لم يتم العثور على هذا القسم. |
| `Shop.ItemNotFound` | 404 | M6 | Member, staff | This product was not found. | لم يتم العثور على هذا المنتج. |
| `Media.NotFound` | 404 | M7 | Member, staff | This image was not found or is not ready. Upload it again. | لم يتم العثور على هذه الصورة أو أنها غير جاهزة. أعد رفعها. |
| `Shop.OutOfStock` | 409 | M6 | Member | This item is out of stock. | نفدت كمية هذا المنتج. |
| `Shop.QuantityAboveMax` | 422 | M6 | Member | You can't reserve that many of this item. | لا يمكنك حجز هذه الكمية من هذا المنتج. |
| `Shop.InsufficientPoints` | 409 | M6 | Member | You don't have enough points for this item. | ليس لديك نقاط كافية لهذا المنتج. |
| `Shop.PointsNotAccepted` | 422 | M6 | Member | This item can't be bought with points. | لا يمكن شراء هذا المنتج بالنقاط. |
| `Shop.ReservationNotFound` | 404 | M6 | Member, staff | This reservation was not found. | لم يتم العثور على هذا الحجز. |
| `Shop.CancelNotAllowed` | 409 | M6 | Member | This reservation can't be cancelled here. Ask the gym staff. | لا يمكن إلغاء هذا الحجز من هنا. اسأل موظفي النادي. |
| `Shop.ReservationNotOpen` | 409 | M6 | Member, staff | This reservation is no longer open. | لم يعد هذا الحجز مفتوحاً. |
| `Post.NotFound` | 404 | M7 | Member | This post was not found. | لم يتم العثور على هذا المنشور. |
| `Comment.NotFound` | 404 | M7 | Member | This comment was not found. | لم يتم العثور على هذا التعليق. |
| `Comment.NotAuthor` | 403 | M7 | Member | You can only delete your own comments. | يمكنك حذف تعليقاتك فقط. |
| `Post.NotAuthor` | 403 | M7 | Member | Only the author can see who viewed this story. | يمكن لصاحب القصة فقط رؤية من شاهدها. |
| `Post.StoryNotLikeable` | 409 | M7 | Member | Stories cannot be liked. | لا يمكن الإعجاب بالقصص. |
| `Comment.ReplyTooDeep` | 422 | M7 | Member | You can't reply to a reply. Reply to the main comment. | لا يمكنك الرد على رد. أضف ردك على التعليق الأساسي. |
| `Message.NotFound` | 404 | M8 | Member, staff | This message was not found. | لم يتم العثور على هذه الرسالة. |
| `Message.NotModeratable` | 422 | M8 | Staff | Only a General channel message can be removed here. Direct messages go through reports. | يمكن إزالة رسائل القناة العامة فقط من هنا. أما الرسائل الخاصة فتتم عبر البلاغات. |
| `Partner.RequestPending` | 409 | M8 | Member | There is already a pending request with this member. | يوجد طلب معلّق مع هذا العضو. |
| `Report.AlreadyReported` | 409 | M9 | Member | You already reported this. | لقد أبلغت عن هذا من قبل. |
| `Comeback.CaseNotPending` | 409 | M10 | Staff | This case was already handled. | تمت معالجة هذه الحالة من قبل. |
| `Assistant.RateLimited` | 429 | M11 | Member | Try again in a minute. | حاول مرة أخرى بعد دقيقة. |
| `Assistant.ConversationNotFound` | 404 | M11 | Member | This conversation was not found. | لم يتم العثور على هذه المحادثة. |
| `Assistant.Unavailable` | 503 | M11 | Member | The assistant is not available right now. Try again later. | المساعد غير متاح حالياً. حاول مرة أخرى لاحقاً. |
| `Escalation.AlreadyOpen` | 409 | M11 | Member | This question is already with the staff. | هذا السؤال لدى الفريق بالفعل. |
| `Escalation.QuestionNotFound` | 404 | M11 | Member | This question was not found in the conversation. | لم يتم العثور على هذا السؤال في المحادثة. |
| `Escalation.NotFound` | 404 | M11 | Staff | This escalation was not found. | لم يتم العثور على هذا التصعيد. |
| `Escalation.NotOpen` | 409 | M11 | Staff | This escalation is no longer open. | لم يعد هذا التصعيد مفتوحاً. |
| `Coach.NoMatchingSessions` | 422 | M11 | Member | No upcoming session fits this request. Try other times or another goal. | لا توجد جلسة قادمة تناسب طلبك. جرّب أوقاتاً أخرى أو هدفاً مختلفاً. |
| `Coach.PlanNotFound` | 404 | M11 | Member | This plan was not found. | لم يتم العثور على هذه الخطة. |
| `Coach.ItemNotFound` | 404 | M11 | Member | This item is not part of the plan. | هذا العنصر ليس جزءاً من الخطة. |
| `Coach.PlanNotAccepted` | 409 | M11 | Member | Accept the plan before booking its sessions. | اقبل الخطة قبل حجز جلساتها. |
| `Coach.PlanNotDraft` | 409 | M11 | Member | This plan was already accepted or declined. | تم قبول هذه الخطة أو رفضها من قبل. |
| `Coach.RateLimited` | 429 | M11 | Member | Try again in a minute. | حاول مرة أخرى بعد دقيقة. |
| `Coach.Unavailable` | 503 | M11 | Member | The coach is not available right now. Try again later. | المدرب غير متاح حالياً. حاول مرة أخرى لاحقاً. |
