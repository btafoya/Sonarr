import React from 'react';
import Label from 'Components/Label';
import Tooltip from 'Components/Tooltip/Tooltip';
import { kinds, tooltipPositions } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import { ReleaseCaptions as ReleaseCaptionsModel } from './useReleases';

const matchLabels = {
  exact: () => translate('CaptionMatchExact'),
  close: () => translate('CaptionMatchClose'),
  group: () => translate('CaptionMatchGroup'),
};

interface ReleaseCaptionsProps {
  captions?: ReleaseCaptionsModel;
}

function ReleaseCaptions({ captions }: ReleaseCaptionsProps) {
  if (!captions) {
    return null;
  }

  const {
    match,
    subtitle,
    hearingImpaired,
    downloadCount,
    available,
    episodesWithSubtitles,
    episodeCount,
  } = captions;

  // Packs: how many of the release's episodes have any subtitle
  const episodeLabel =
    episodeCount > 1 ? (
      <Label
        kind={episodesWithSubtitles ? kinds.DEFAULT : kinds.DANGER}
        outline={true}
      >
        {translate('CaptionsEpisodeCount', {
          count: episodesWithSubtitles,
          total: episodeCount,
        })}
      </Label>
    ) : null;

  if (match === 'none') {
    return (
      <>
        {episodeCount <= 1 && available > 0 ? (
          <Label
            kind={kinds.DEFAULT}
            outline={true}
            title={translate('CaptionsNoMatchTooltip', { count: available })}
          >
            {translate('CaptionsAvailableCount', { count: available })}
          </Label>
        ) : null}
        {episodeCount <= 1 && available === 0 ? (
          <Label
            kind={kinds.DANGER}
            outline={true}
            title={translate('CaptionsNoneTooltip')}
          >
            {translate('CaptionsNone')}
          </Label>
        ) : null}
        {episodeLabel}
      </>
    );
  }

  return (
    <>
      <Tooltip
        anchor={
          <span>
            <Label
              kind={match === 'group' ? kinds.WARNING : kinds.SUCCESS}
              outline={match !== 'exact'}
            >
              {matchLabels[match]()}
            </Label>

            {hearingImpaired ? <Label kind={kinds.INFO}>SDH</Label> : null}
          </span>
        }
        tooltip={
          <div>
            <div>{subtitle}</div>
            <div>
              {translate('CaptionsDownloadCount', { count: downloadCount })}
            </div>
          </div>
        }
        position={tooltipPositions.BOTTOM}
      />
      {episodeLabel}
    </>
  );
}

export default ReleaseCaptions;
