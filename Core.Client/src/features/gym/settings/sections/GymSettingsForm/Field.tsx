import { Controller } from 'react-hook-form'
import Input from '@/kit/ui/Input'
import { FormItem } from '@/kit/ui/Form'
import type { GymSettingsFieldProps } from '../../interfaces'

const Field = ({
    form,
    name,
    label,
    hint,
    textArea,
    inputMode = 'text',
    ltr,
}: GymSettingsFieldProps) => {
    const error = form.formState.errors[name]

    return (
        <FormItem
            label={label}
            htmlFor={name}
            invalid={!!error}
            errorMessage={error?.message}
        >
            <Controller
                name={name}
                control={form.control}
                render={({ field }) => (
                    <Input
                        id={name}
                        textArea={textArea}
                        inputMode={inputMode}
                        autoComplete="off"
                        dir={ltr ? 'ltr' : undefined}
                        {...field}
                    />
                )}
            />
            {hint && !error && (
                <p className="mt-1 text-xs text-gray-500 dark:text-gray-400">
                    {hint}
                </p>
            )}
        </FormItem>
    )
}

export default Field
