import type { DirectoryOptionDto } from '@/infrastructure/api/gym/directoryApi'

export const optionName = (option: DirectoryOptionDto, language: string) =>
    language.startsWith('ar') ? option.nameAr : option.nameEn
