import React, { useCallback } from 'react';
import Alert from 'Components/Alert';
import FieldSet from 'Components/FieldSet';
import Form from 'Components/Form/Form';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContentBody from 'Components/Page/PageContentBody';
import PageHeading from 'Components/Page/PageHeading';
import { inputTypes, kinds } from 'Helpers/Props';
import settingsStyles from 'Settings/Settings.module.css';
import SettingsPage from 'Settings/SettingsPage';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import {
  CaptionsSettingsModel,
  useManageCaptionsSettings,
} from './useCaptionsSettings';

function CaptionsSettings() {
  const {
    isFetching,
    isFetched,
    error,
    hasPendingChanges,
    hasSettings,
    settings,
    isSaving,
    validationErrors,
    validationWarnings,
    saveSettings,
    updateSetting,
  } = useManageCaptionsSettings();

  const handleInputChange = useCallback(
    ({ name, value }: InputChanged<string>) => {
      updateSetting(name as keyof CaptionsSettingsModel, value);
    },
    [updateSetting]
  );

  const handleSavePress = useCallback(() => {
    saveSettings();
  }, [saveSettings]);

  return (
    <SettingsPage
      title={translate('CaptionsSettings')}
      hasPendingChanges={hasPendingChanges}
      isSaving={isSaving}
      onSavePress={handleSavePress}
    >
      <PageContentBody>
        <div className={settingsStyles.section}>
          <PageHeading
            scope={translate('Settings')}
            title={translate('Captions')}
          />

          {isFetching && !isFetched ? <LoadingIndicator /> : null}

          {!isFetching && error ? (
            <Alert kind={kinds.DANGER}>
              {translate('CaptionsSettingsLoadError')}
            </Alert>
          ) : null}

          {hasSettings && isFetched && !error ? (
            <Form
              id="captionsSettings"
              validationErrors={validationErrors}
              validationWarnings={validationWarnings}
            >
              <FieldSet legend={translate('OpenSubtitles')}>
                <FormRow>
                  <FormLabel>{translate('OpenSubtitlesApiKey')}</FormLabel>

                  <FormInputHelpText
                    text={translate('OpenSubtitlesApiKeyHelpText')}
                  />
                  <FormInput
                    type={inputTypes.PASSWORD}
                    name="openSubtitlesApiKey"
                    onChange={handleInputChange}
                    {...settings.openSubtitlesApiKey}
                  />
                </FormRow>
              </FieldSet>
            </Form>
          ) : null}
        </div>
      </PageContentBody>
    </SettingsPage>
  );
}

export default CaptionsSettings;
