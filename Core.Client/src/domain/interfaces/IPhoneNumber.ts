/**
 * A user can hold more than one phone number (e.g. Mobile + Work). Managed
 * through its own CRUD resource (GET/POST/PUT/DELETE /account/phone-numbers)
 * — NOT nested inside the profile. Confirmed against AccountController.cs:
 * Add/UpdatePhoneNumberCommand bind Name/DialCode/Number directly (no
 * separate request DTO), and GetMyPhoneNumbersQuery returns the same shape.
 */
export interface IPhoneNumber {
    id: string
    name: string
    dialCode: string
    number: string
    /** True once the number was confirmed with an SMS code (Phase 6). Changing the number clears it. */
    isVerified: boolean
}
