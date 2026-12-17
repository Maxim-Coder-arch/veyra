import { ElectronAPI } from '@electron-toolkit/preload'

export interface WindowControls {
  minimize: () => Promise<void>
  toggleMaximize: () => Promise<void>
  close: () => Promise<void>
  isMaximized: () => Promise<boolean>
  onMaximizedChange: (listener: (maximized: boolean) => void) => () => void
}

export interface DesktopApi {
  windowControls: WindowControls
}

declare global {
  interface Window {
    electron: ElectronAPI
    api: DesktopApi
  }
}
