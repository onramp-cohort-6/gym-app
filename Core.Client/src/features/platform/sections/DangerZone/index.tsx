import RevokeAllSection from '../RevokeAll'

/** The one action that cannot be taken back lightly: sign-out-everyone (needs the password and the MFA code when MFA is on). */
const DangerZoneSection = () => (
    <div className="grid gap-3">
        <RevokeAllSection />
    </div>
)

export default DangerZoneSection
