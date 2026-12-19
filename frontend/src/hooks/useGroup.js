import { useOutletContext } from 'react-router';

/** The group and the update counters that GroupLayout provides to the pages inside it. */
export const useGroup = () => useOutletContext();
