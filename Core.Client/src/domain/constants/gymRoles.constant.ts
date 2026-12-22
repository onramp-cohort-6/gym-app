/**
 * Ids of the default gym roles the client has to recognise. They must match `GymRoles` in the backend
 * (`Core.Domain/Gyms/GymRoles.cs`). Compare ids, never role names: a gym can rename or add roles.
 */
export const GYM_ROLE_ID = {
    /** The default Member role: a person who joined the gym and uses the mobile app. */
    member: '00000000-0000-0000-0000-000000000006',
} as const
