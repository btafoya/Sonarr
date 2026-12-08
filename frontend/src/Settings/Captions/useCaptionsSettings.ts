import { useManageSettings } from 'Settings/useSettings';

export interface CaptionsSettingsModel {
  openSubtitlesApiKey: string;
}

const PATH = '/settings/captions';

export const useManageCaptionsSettings = () => {
  return useManageSettings<CaptionsSettingsModel>(PATH);
};
