import { cloneElement } from 'react'
import { useTranslation } from 'react-i18next'
import Logo from '@/kit/template/Logo'
import LanguageSwitch from '@/components/LanguageSwitch'
import type { CommonProps } from '@/kit/types/common'

type SideProps = CommonProps

const Side = ({ children, ...rest }: SideProps) => {
    const { t } = useTranslation()
    return (
        <div className="flex h-full p-6 bg-white dark:bg-gray-950">
            <div className=" flex flex-col justify-center items-center flex-1">
                <div className="w-full xl:max-w-[450px] px-8 max-w-[380px]">
                    <LanguageSwitch className="justify-end mb-6" />
                    {children
                        ? cloneElement(children as React.ReactElement, {
                              ...rest,
                          })
                        : null}
                </div>
            </div>
            {/* Brand panel in the mobile app palette (docs/design/tokens.json): navy surface, red-pink accent. */}
            <div className="py-10 px-10 lg:flex flex-col flex-1 justify-between hidden rounded-3xl relative overflow-hidden xl:max-w-[520px] 2xl:max-w-[720px] bg-[#191f28]">
                <div
                    aria-hidden="true"
                    className="absolute -top-24 -right-24 h-80 w-80 rounded-full bg-[#ea0142] opacity-30 blur-3xl"
                />
                <div
                    aria-hidden="true"
                    className="absolute -bottom-32 -left-20 h-96 w-96 rounded-full bg-[#ff527b] opacity-15 blur-3xl"
                />
                <div className="relative">
                    <Logo type="full" mode="dark" />
                </div>
                <div className="relative">
                    <div className="mb-5 h-1 w-14 rounded-full bg-[#ea0142]" />
                    <h3 className="mb-3 text-4xl font-extrabold leading-tight text-white">
                        {t('authSide.title')}
                    </h3>
                    <p className="max-w-sm text-base font-medium text-[#a5afbd]">
                        {t('authSide.body')}
                    </p>
                </div>
            </div>
        </div>
    )
}

export default Side
