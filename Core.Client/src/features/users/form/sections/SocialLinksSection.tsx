import { useFormContext } from 'react-hook-form'
import AdaptiveCard from '@/kit/shared/AdaptiveCard'
import Input from '@/kit/ui/Input'
import { FormItem } from '@/kit/ui/Form'
import {
    PiFacebookLogoDuotone,
    PiTwitterLogoDuotone,
    PiLinkedinLogoDuotone,
    PiPinterestLogoDuotone,
} from 'react-icons/pi'
import type { UserEditFormValues } from '../UserForm'

const SocialLinksSection = () => {
    const { register } = useFormContext<UserEditFormValues>()

    return (
        <AdaptiveCard>
            <h5 className="mb-4">Social Links</h5>
            <div className="flex flex-col gap-4">
                <FormItem label="Facebook">
                    <Input
                        {...register('facebook')}
                        prefix={
                            <PiFacebookLogoDuotone className="text-blue-600" />
                        }
                        placeholder="facebook.com/username"
                    />
                </FormItem>
                <FormItem label="Twitter / X">
                    <Input
                        {...register('twitter')}
                        prefix={
                            <PiTwitterLogoDuotone className="text-sky-500" />
                        }
                        placeholder="twitter.com/username"
                    />
                </FormItem>
                <FormItem label="LinkedIn">
                    <Input
                        {...register('linkedIn')}
                        prefix={
                            <PiLinkedinLogoDuotone className="text-blue-700" />
                        }
                        placeholder="linkedin.com/in/username"
                    />
                </FormItem>
                <FormItem label="Pinterest">
                    <Input
                        {...register('pinterest')}
                        prefix={
                            <PiPinterestLogoDuotone className="text-red-600" />
                        }
                        placeholder="pinterest.com/username"
                    />
                </FormItem>
            </div>
        </AdaptiveCard>
    )
}

export default SocialLinksSection
