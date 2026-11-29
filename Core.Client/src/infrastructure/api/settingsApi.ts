import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import type { Direction, LayoutType, Mode } from '@/kit/types/theme'

export interface GlobalThemeSettings {
    mode: Mode
    themeSchema: string
    direction: Direction
    layoutType: LayoutType
}

export async function apiGetThemeSettings() {
    const raw = await apiClient.get<GlobalThemeSettings>(
        endpointConfig.settingsTheme,
    )
    return handleResponse<ApiResponse<GlobalThemeSettings>>(raw)
}

export async function apiSaveThemeSettings(settings: GlobalThemeSettings) {
    const raw = await apiClient.put<null>(
        endpointConfig.settingsTheme,
        settings,
    )
    return handleResponse<ApiResponse<null>>(raw)
}
