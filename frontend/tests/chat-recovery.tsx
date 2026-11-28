
import {createRoot} from 'react-dom/client'
import {SalesChatWidget} from '../src/SalesStrategyPage'
createRoot(document.getElementById('root')!).render(<SalesChatWidget initiallyOpen model={{enabled:true,available:true,model:'synthetic'}}/>)
