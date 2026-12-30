import { useEffect, useMemo, useRef, useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useTranslation } from 'react-i18next'
import { z } from 'zod'
import Alert from '@/kit/ui/Alert'
import Button from '@/kit/ui/Button'
import { Form, FormItem } from '@/kit/ui/Form'
import Input from '@/kit/ui/Input'
import Select from '@/kit/ui/Select'
import Spinner from '@/kit/ui/Spinner'
import { MAX_PDF_BYTES, PDF_TYPE, isPdf } from '../../hooks/uploadPdf'
import type {
    DocumentFormProps,
    DocumentValues,
    KnowledgeSourceType,
} from '../../interfaces'

const WRITTEN_TYPES: KnowledgeSourceType[] = ['Text', 'Faq', 'Policy']
const LANGUAGES = ['en', 'ar']

const EMPTY: DocumentValues = {
    title: '',
    sourceType: 'Text',
    language: 'en',
    content: '',
    file: null,
}

const DocumentForm = ({
    item,
    edited,
    isSubmitting,
    onSubmit,
    onCancel,
}: DocumentFormProps) => {
    const { t } = useTranslation()
    const { document } = edited
    const isUpload = item?.sourceType === 'Upload'

    const fileInput = useRef<HTMLInputElement>(null)
    const [hasUploadFailed, setHasUploadFailed] = useState(false)

    const schema = useMemo(
        () =>
            z
                .object({
                    title: z
                        .string()
                        .trim()
                        .min(1, t('gym.knowledge.required')),
                    sourceType: z.enum(['Upload', 'Text', 'Faq', 'Policy']),
                    language: z.string(),
                    content: z.string().trim(),
                    file: z.instanceof(File).nullable(),
                })
                .refine(
                    (values) =>
                        isUpload ||
                        values.file !== null ||
                        values.content !== '',
                    {
                        path: ['content'],
                        message: t('gym.knowledge.required'),
                    },
                ),
        [t, isUpload],
    )
    const {
        control,
        handleSubmit,
        reset,
        setValue,
        setError,
        clearErrors,
        formState: { errors },
    } = useForm<DocumentValues>({
        resolver: zodResolver(schema),
        defaultValues: EMPTY,
    })
    const file = useWatch({ control, name: 'file' })

    const pickFile = async (picked: File) => {
        setHasUploadFailed(false)
        clearErrors('file')
        const refusal = !(await isPdf(picked))
            ? t('gym.knowledge.notPdf')
            : picked.size > MAX_PDF_BYTES
              ? t('gym.knowledge.pdfTooLarge', {
                    max: MAX_PDF_BYTES / 1024 / 1024,
                })
              : null
        setValue('file', refusal ? null : picked)
        if (refusal) setError('file', { message: refusal })
    }

    const submit = async (values: DocumentValues) => {
        setHasUploadFailed(false)
        const isSaved = await onSubmit(values)
        if (!isSaved && values.file) setHasUploadFailed(true)
    }

    useEffect(() => {
        if (!document) return
        reset({
            title: document.title,
            sourceType: document.sourceType,
            language: document.language,
            content: document.content ?? '',
            file: null,
        })
    }, [document, reset])

    if (item && edited.hasFailed) {
        return (
            <Alert showIcon type="danger" title={t('gym.knowledge.openFailed')}>
                <Button size="sm" onClick={edited.retry}>
                    {t('gym.knowledge.retry')}
                </Button>
            </Alert>
        )
    }
    if (item && !document) {
        return (
            <div className="flex justify-center py-10">
                <Spinner size={32} />
            </div>
        )
    }

    const typeOptions = WRITTEN_TYPES.map((value) => ({
        value,
        label: t(`gym.knowledge.types.${value}`),
    }))
    const languageOptions = LANGUAGES.map((value) => ({
        value,
        label: t(`gym.knowledge.languages.${value}`),
    }))

    return (
        <Form onSubmit={handleSubmit(submit)}>
            {!item && (
                <FormItem
                    invalid={Boolean(errors.file)}
                    errorMessage={errors.file?.message}
                >
                    <input
                        ref={fileInput}
                        hidden
                        type="file"
                        accept={PDF_TYPE}
                        onChange={(event) => {
                            const picked = event.target.files?.[0]
                            // Choosing the same file again must count as a change.
                            event.target.value = ''
                            if (picked) void pickFile(picked)
                        }}
                    />
                    <div className="flex w-full flex-wrap items-center gap-2">
                        <Button
                            size="sm"
                            type="button"
                            disabled={isSubmitting}
                            onClick={() => fileInput.current?.click()}
                        >
                            {t('gym.knowledge.uploadPdf')}
                        </Button>
                        {file && (
                            <>
                                <span className="break-all" dir="auto">
                                    {file.name}
                                </span>
                                <Button
                                    size="sm"
                                    type="button"
                                    variant="plain"
                                    disabled={isSubmitting}
                                    onClick={() => {
                                        setHasUploadFailed(false)
                                        setValue('file', null)
                                    }}
                                >
                                    {t('gym.knowledge.removeFile')}
                                </Button>
                            </>
                        )}
                    </div>
                </FormItem>
            )}
            {hasUploadFailed && (
                <Alert showIcon className="mb-6" type="danger">
                    {t('gym.knowledge.uploadFailed')}
                </Alert>
            )}
            <FormItem
                label={t('gym.knowledge.titleField')}
                htmlFor="document-title"
                invalid={Boolean(errors.title)}
                errorMessage={errors.title?.message}
            >
                <Controller
                    name="title"
                    control={control}
                    render={({ field }) => (
                        <Input id="document-title" dir="auto" {...field} />
                    )}
                />
            </FormItem>
            {!isUpload && !file && (
                <FormItem label={t('gym.knowledge.type')}>
                    <Controller
                        name="sourceType"
                        control={control}
                        render={({ field }) => (
                            <Select
                                isSearchable={false}
                                aria-label={t('gym.knowledge.type')}
                                options={typeOptions}
                                value={typeOptions.find(
                                    (option) => option.value === field.value,
                                )}
                                onChange={(option) =>
                                    option && field.onChange(option.value)
                                }
                            />
                        )}
                    />
                </FormItem>
            )}
            <FormItem label={t('gym.knowledge.language')}>
                <Controller
                    name="language"
                    control={control}
                    render={({ field }) => (
                        <Select
                            isSearchable={false}
                            aria-label={t('gym.knowledge.language')}
                            options={languageOptions}
                            value={languageOptions.find(
                                (option) => option.value === field.value,
                            )}
                            onChange={(option) =>
                                option && field.onChange(option.value)
                            }
                        />
                    )}
                />
            </FormItem>
            {isUpload || file ? (
                <p className="mb-6">{t('gym.knowledge.uploadedFileHint')}</p>
            ) : (
                <FormItem
                    label={t('gym.knowledge.content')}
                    htmlFor="document-content"
                    invalid={Boolean(errors.content)}
                    errorMessage={errors.content?.message}
                    extra={
                        <span className="ms-2 text-xs">
                            {t('gym.knowledge.contentHint')}
                        </span>
                    }
                >
                    <Controller
                        name="content"
                        control={control}
                        render={({ field }) => (
                            <Input
                                textArea
                                id="document-content"
                                dir="auto"
                                rows={12}
                                {...field}
                            />
                        )}
                    />
                </FormItem>
            )}
            <div className="mt-6 flex justify-end gap-2">
                <Button
                    type="button"
                    disabled={isSubmitting}
                    onClick={onCancel}
                >
                    {t('gym.knowledge.cancel')}
                </Button>
                <Button type="submit" variant="solid" loading={isSubmitting}>
                    {t('gym.knowledge.save')}
                </Button>
            </div>
        </Form>
    )
}

export default DocumentForm
