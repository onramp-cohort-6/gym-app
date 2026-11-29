import { useFormContext, Controller } from 'react-hook-form'
import Switcher from '@/kit/ui/Switcher'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import type { UserEditFormValues } from '../UserForm'

const AccountStatusSection = () => {
    const { control } = useFormContext<UserEditFormValues>()

    return (
        <AdaptiveCard>
            <h5 className="mb-4">Account</h5>
            <div className="flex items-center justify-between">
                <span>Active</span>
                <Controller
                    name="isActive"
                    control={control}
                    render={({ field }) => (
                        <Switcher
                            checked={field.value ?? true}
                            onChange={field.onChange}
                        />
                    )}
                />
            </div>
        </AdaptiveCard>
    )
}

export default AccountStatusSection
